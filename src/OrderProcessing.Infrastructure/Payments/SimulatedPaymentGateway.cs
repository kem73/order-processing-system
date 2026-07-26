using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderProcessing.Application.Common.Interfaces;

namespace OrderProcessing.Infrastructure.Payments;

public sealed class PaymentGatewaySettings
{
    public const string SectionName = "PaymentGateway";
    public string Provider { get; set; } = "Simulated";
    public double SuccessRate { get; set; } = 0.95;
    public int SimulatedDelayMs { get; set; } = 100;
}

public sealed class SimulatedPaymentGateway(
    IOptions<PaymentGatewaySettings> settings,
    ILogger<SimulatedPaymentGateway> logger) : IPaymentGateway
{
    private readonly PaymentGatewaySettings _settings = settings.Value;

    public async Task<PaymentGatewayResult> ProcessPaymentAsync(
        PaymentGatewayRequest request, CancellationToken cancellationToken = default)
    {
        if (_settings.SimulatedDelayMs > 0)
            await Task.Delay(_settings.SimulatedDelayMs, cancellationToken);

        var success = Random.Shared.NextDouble() <= _settings.SuccessRate;

        if (success)
        {
            var transactionId = $"TXN-{Guid.NewGuid():N}".ToUpperInvariant();
            logger.LogInformation("Payment gateway approved {Reference} for order {OrderId}, txn {TransactionId}",
                request.PaymentReference, request.OrderId, transactionId);
            return new PaymentGatewayResult(true, transactionId, null);
        }

        logger.LogWarning("Payment gateway declined {Reference} for order {OrderId}",
            request.PaymentReference, request.OrderId);
        return new PaymentGatewayResult(false, null, "Payment gateway declined the transaction.");
    }

    public async Task<PaymentGatewayResult> RefundPaymentAsync(
        RefundGatewayRequest request, CancellationToken cancellationToken = default)
    {
        if (_settings.SimulatedDelayMs > 0)
            await Task.Delay(_settings.SimulatedDelayMs, cancellationToken);

        var transactionId = $"RFD-{Guid.NewGuid():N}".ToUpperInvariant();
        logger.LogInformation("Payment gateway refunded order {OrderId}, txn {TransactionId}, reason: {Reason}",
            request.OrderId, transactionId, request.Reason);
        return new PaymentGatewayResult(true, transactionId, null);
    }
}
