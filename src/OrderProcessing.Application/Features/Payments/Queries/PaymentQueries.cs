using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Payments.Queries;

public sealed record PaymentDto(
    Guid Id, Guid OrderId, decimal Amount, string Currency, string Status,
    string PaymentReference, string? FailureReason, DateTime CreatedAt, DateTime? ProcessedAt);

public sealed record GetPaymentByOrderQuery(Guid OrderId) : IRequest<Result<PaymentDto>>;

public sealed class GetPaymentByOrderQueryHandler(IPaymentRepository paymentRepository)
    : IRequestHandler<GetPaymentByOrderQuery, Result<PaymentDto>>
{
    public async Task<Result<PaymentDto>> Handle(GetPaymentByOrderQuery request, CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.GetByOrderIdAsync(request.OrderId, cancellationToken);
        if (payment is null)
            return Result.Failure<PaymentDto>(Error.NotFound("Payment.NotFound", "Payment not found."));

        return Result.Success(new PaymentDto(
            payment.Id, payment.OrderId, payment.Amount.Amount, payment.Amount.Currency,
            payment.Status.ToString(), payment.PaymentReference, payment.FailureReason,
            payment.CreatedAt, payment.ProcessedAt));
    }
}

public sealed record GetPaymentHistoryQuery(Guid OrderId) : IRequest<Result<IReadOnlyList<PaymentHistoryDto>>>;

public sealed record PaymentHistoryDto(Guid Id, string Description, DateTime OccurredAt);

public sealed class GetPaymentHistoryQueryHandler(IPaymentRepository paymentRepository)
    : IRequestHandler<GetPaymentHistoryQuery, Result<IReadOnlyList<PaymentHistoryDto>>>
{
    public async Task<Result<IReadOnlyList<PaymentHistoryDto>>> Handle(GetPaymentHistoryQuery request, CancellationToken cancellationToken)
    {
        var payments = await paymentRepository.GetHistoryByOrderIdAsync(request.OrderId, cancellationToken);
        var history = payments.SelectMany(p => p.History.Select(h => new PaymentHistoryDto(h.Id, h.Description, h.OccurredAt))).ToList();
        return Result.Success<IReadOnlyList<PaymentHistoryDto>>(history);
    }
}
