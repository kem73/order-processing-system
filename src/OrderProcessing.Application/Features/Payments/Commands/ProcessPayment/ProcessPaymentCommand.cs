using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Features.Payments.Commands.ProcessPayment;
using OrderProcessing.Domain.Entities.Payments;
using OrderProcessing.Domain.ValueObjects;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Payments.Commands.ProcessPayment;

public sealed record ProcessPaymentCommand(
    Guid OrderId, decimal Amount, string Currency = "USD", string? IdempotencyKey = null)
    : IRequest<Result<ProcessPaymentResponse>>;

public sealed record ProcessPaymentResponse(Guid PaymentId, string PaymentReference, string Status);

public sealed class ProcessPaymentCommandValidator : AbstractValidator<ProcessPaymentCommand>
{
    public ProcessPaymentCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Currency).NotEmpty().Length(3);
        RuleFor(x => x.IdempotencyKey).MaximumLength(128).When(x => x.IdempotencyKey is not null);
    }
}

public sealed class ProcessPaymentCommandHandler(
    IOrderRepository orderRepository,
    IPaymentRepository paymentRepository,
    IPaymentGateway paymentGateway,
    IIdempotencyService idempotencyService,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher domainEventDispatcher)
    : IRequestHandler<ProcessPaymentCommand, Result<ProcessPaymentResponse>>
{
    private static readonly TimeSpan IdempotencyTtl = TimeSpan.FromHours(24);

    public async Task<Result<ProcessPaymentResponse>> Handle(ProcessPaymentCommand request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var cached = await idempotencyService.GetAsync<ProcessPaymentResponse>(request.IdempotencyKey, cancellationToken);
            if (cached is not null)
                return Result.Success(cached);

            var existingByKey = await paymentRepository.GetByIdempotencyKeyAsync(request.IdempotencyKey, cancellationToken);
            if (existingByKey is not null)
            {
                var existingResponse = MapResponse(existingByKey);
                await idempotencyService.StoreAsync(request.IdempotencyKey, existingResponse, IdempotencyTtl, cancellationToken);
                return Result.Success(existingResponse);
            }
        }

        var order = await orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            return Result.Failure<ProcessPaymentResponse>(Error.NotFound("Order.NotFound", "Order not found."));

        if (request.Amount != order.TotalAmount.Amount)
            return Result.Failure<ProcessPaymentResponse>(Error.Validation("Payment.AmountMismatch",
                $"Payment amount {request.Amount:F2} must equal order total {order.TotalAmount.Amount:F2}."));

        if (!string.Equals(request.Currency, order.TotalAmount.Currency, StringComparison.OrdinalIgnoreCase))
            return Result.Failure<ProcessPaymentResponse>(Error.Validation("Payment.CurrencyMismatch",
                $"Payment currency must be {order.TotalAmount.Currency}."));

        var existingPayment = await paymentRepository.GetByOrderIdAsync(request.OrderId, cancellationToken);
        if (existingPayment?.Status == Domain.Enums.PaymentStatus.Succeeded)
            return Result.Failure<ProcessPaymentResponse>(Error.Conflict("Payment.AlreadyPaid", "Order has already been paid."));

        var amountResult = Money.Create(request.Amount, request.Currency);
        if (amountResult.IsFailure)
            return Result.Failure<ProcessPaymentResponse>(amountResult.Error);

        Payment payment;
        try
        {
            payment = Payment.Create(order.Id, amountResult.Value, order.TotalAmount, request.IdempotencyKey);
        }
        catch (Domain.Exceptions.BusinessRuleViolationException ex)
        {
            return Result.Failure<ProcessPaymentResponse>(Error.Validation(ex.Code, ex.Message));
        }

        payment.MarkAsProcessing();

        var gatewayResult = await paymentGateway.ProcessPaymentAsync(
            new PaymentGatewayRequest(order.Id, request.Amount, request.Currency, payment.PaymentReference),
            cancellationToken);

        if (gatewayResult.Success)
        {
            payment.MarkAsSucceeded();
            if (!string.IsNullOrWhiteSpace(gatewayResult.TransactionId))
                payment.SetGatewayTransactionId(gatewayResult.TransactionId);

            try { order.MarkAsPaid(payment.PaymentReference); }
            catch (Domain.Exceptions.BusinessRuleViolationException ex)
            {
                payment.MarkAsFailed(ex.Message);
                await paymentRepository.AddAsync(payment, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return Result.Failure<ProcessPaymentResponse>(Error.Validation(ex.Code, ex.Message));
            }
        }
        else
        {
            payment.MarkAsFailed(gatewayResult.FailureReason ?? "Payment gateway declined the transaction.");
        }

        await paymentRepository.AddAsync(payment, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var allEvents = payment.DomainEvents.Concat(order.DomainEvents).ToList();
        await domainEventDispatcher.DispatchAsync(allEvents, cancellationToken);
        payment.ClearDomainEvents();
        order.ClearDomainEvents();

        var response = MapResponse(payment);

        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
            await idempotencyService.StoreAsync(request.IdempotencyKey, response, IdempotencyTtl, cancellationToken);

        return Result.Success(response);
    }

    private static ProcessPaymentResponse MapResponse(Payment payment) =>
        new(payment.Id, payment.PaymentReference, payment.Status.ToString());
}
