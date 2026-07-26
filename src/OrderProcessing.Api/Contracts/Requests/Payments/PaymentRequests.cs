namespace OrderProcessing.Api.Contracts.Requests.Payments;

public sealed record ProcessPaymentRequest(
    Guid OrderId, decimal Amount, string Currency = "USD", string? IdempotencyKey = null);

public sealed record RefundPaymentRequest(Guid OrderId, string Reason);
