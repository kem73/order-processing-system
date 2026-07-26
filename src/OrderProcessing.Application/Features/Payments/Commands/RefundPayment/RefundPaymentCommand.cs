using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Features.Inventory.Commands.ReleaseStock;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Payments.Commands.RefundPayment;

public sealed record RefundPaymentCommand(Guid OrderId, string Reason) : IRequest<Result>;

public sealed class RefundPaymentCommandValidator : AbstractValidator<RefundPaymentCommand>
{
    public RefundPaymentCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class RefundPaymentCommandHandler(
    IOrderRepository orderRepository,
    IPaymentRepository paymentRepository,
    IPaymentGateway paymentGateway,
    IUnitOfWork unitOfWork,
    IMediator mediator,
    IDomainEventDispatcher domainEventDispatcher)
    : IRequestHandler<RefundPaymentCommand, Result>
{
    public async Task<Result> Handle(RefundPaymentCommand request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            return Result.Failure(Error.NotFound("Order.NotFound", "Order not found."));

        var payment = await paymentRepository.GetByOrderIdAsync(request.OrderId, cancellationToken);
        if (payment is null)
            return Result.Failure(Error.NotFound("Payment.NotFound", "Payment not found."));

        var gatewayResult = await paymentGateway.RefundPaymentAsync(
            new RefundGatewayRequest(order.Id, payment.Id, payment.Amount.Amount, payment.Amount.Currency, request.Reason),
            cancellationToken);

        if (!gatewayResult.Success)
            return Result.Failure(Error.Validation("Payment.RefundFailed", gatewayResult.FailureReason ?? "Refund was declined by the payment gateway."));

        try
        {
            payment.Refund(request.Reason);
            order.Refund(request.Reason);
        }
        catch (Domain.Exceptions.BusinessRuleViolationException ex)
        {
            return Result.Failure(Error.Validation(ex.Code, ex.Message));
        }

        foreach (var item in order.Items)
        {
            var releaseResult = await mediator.Send(new ReleaseStockCommand(item.ProductId, item.Quantity, order.Id), cancellationToken);
            if (releaseResult.IsFailure)
                return releaseResult;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var allEvents = payment.DomainEvents.Concat(order.DomainEvents).ToList();
        await domainEventDispatcher.DispatchAsync(allEvents, cancellationToken);
        payment.ClearDomainEvents();
        order.ClearDomainEvents();

        return Result.Success();
    }
}
