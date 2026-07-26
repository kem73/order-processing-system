using Microsoft.Extensions.Logging;
using OrderProcessing.Application.Common.Interfaces;

namespace OrderProcessing.Infrastructure.Payments;

public sealed class DeterministicPaymentGateway(ILogger<DeterministicPaymentGateway> logger) : IPaymentGateway
{
    public Task<PaymentGatewayResult> ProcessPaymentAsync(
        PaymentGatewayRequest request, CancellationToken cancellationToken = default)
    {
        var transactionId = $"TXN-{request.PaymentReference}";
        logger.LogInformation("Payment approved {Reference} for order {OrderId}, txn {TransactionId}",
            request.PaymentReference, request.OrderId, transactionId);
        return Task.FromResult(new PaymentGatewayResult(true, transactionId, null));
    }

    public Task<PaymentGatewayResult> RefundPaymentAsync(
        RefundGatewayRequest request, CancellationToken cancellationToken = default)
    {
        var transactionId = $"RFD-{request.PaymentId:N}";
        logger.LogInformation("Payment refunded order {OrderId}, txn {TransactionId}",
            request.OrderId, transactionId);
        return Task.FromResult(new PaymentGatewayResult(true, transactionId, null));
    }
}
