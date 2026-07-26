namespace OrderProcessing.Application.Common.Interfaces;

public sealed record PaymentGatewayRequest(
    Guid OrderId, decimal Amount, string Currency, string PaymentReference);

public sealed record PaymentGatewayResult(
    bool Success, string? TransactionId, string? FailureReason);

public sealed record RefundGatewayRequest(
    Guid OrderId, Guid PaymentId, decimal Amount, string Currency, string Reason);

public interface IPaymentGateway
{
    Task<PaymentGatewayResult> ProcessPaymentAsync(PaymentGatewayRequest request, CancellationToken cancellationToken = default);
    Task<PaymentGatewayResult> RefundPaymentAsync(RefundGatewayRequest request, CancellationToken cancellationToken = default);
}
