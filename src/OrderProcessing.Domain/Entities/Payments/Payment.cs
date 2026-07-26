using OrderProcessing.Domain.Enums;
using OrderProcessing.Domain.Events;
using OrderProcessing.Domain.Exceptions;
using OrderProcessing.Domain.ValueObjects;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.Entities.Payments;

public sealed class Payment : AggregateRoot, IAuditableEntity
{
    public Guid OrderId { get; private set; }
    public Money Amount { get; private set; } = null!;
    public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;
    public string PaymentReference { get; private set; } = string.Empty;
    public string? IdempotencyKey { get; private set; }
    public string? GatewayTransactionId { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string? CreatedBy { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public string? UpdatedBy { get; private set; }
    public DateTime? ProcessedAt { get; private set; }

    private readonly List<PaymentHistoryEntry> _history = [];
    public IReadOnlyCollection<PaymentHistoryEntry> History => _history.AsReadOnly();

    private Payment() { }

    public static Payment Create(Guid orderId, Money amount, Money orderTotal, string? idempotencyKey = null)
    {
        if (amount.Amount <= 0)
            throw new BusinessRuleViolationException("Payment.InvalidAmount", "Payment amount must be positive.");

        if (amount.Amount != orderTotal.Amount || amount.Currency != orderTotal.Currency)
            throw new BusinessRuleViolationException("Payment.AmountMismatch",
                $"Payment amount must equal order total ({orderTotal.Amount:F2} {orderTotal.Currency}).");

        return new Payment
        {
            OrderId = orderId,
            Amount = amount,
            Status = PaymentStatus.Pending,
            PaymentReference = $"PAY-{Guid.NewGuid():N}".ToUpperInvariant(),
            IdempotencyKey = idempotencyKey,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void MarkAsProcessing()
    {
        if (Status != PaymentStatus.Pending)
            throw new BusinessRuleViolationException("Payment.InvalidStatus", "Payment is not in pending status.");

        Status = PaymentStatus.Processing;
        UpdatedAt = DateTime.UtcNow;
        RecordHistory("Processing started");
    }

    public void MarkAsSucceeded()
    {
        if (Status == PaymentStatus.Succeeded)
            throw new BusinessRuleViolationException("Payment.AlreadyPaid", "Payment has already succeeded.");

        Status = PaymentStatus.Succeeded;
        ProcessedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
        RecordHistory("Payment succeeded");

        RaiseDomainEvent(new PaymentSucceededEvent(Id, OrderId, Amount.Amount, PaymentReference));
    }

    public void SetGatewayTransactionId(string transactionId) => GatewayTransactionId = transactionId;

    public void MarkAsFailed(string reason)
    {
        Status = PaymentStatus.Failed;
        FailureReason = reason;
        ProcessedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
        RecordHistory($"Payment failed: {reason}");

        RaiseDomainEvent(new PaymentFailedEvent(Id, OrderId, Amount.Amount, reason));
    }

    public void Refund(string reason)
    {
        if (Status != PaymentStatus.Succeeded)
            throw new BusinessRuleViolationException("Payment.NotPaid", "Refund only for succeeded payments.");

        Status = PaymentStatus.Refunded;
        UpdatedAt = DateTime.UtcNow;
        RecordHistory($"Refunded: {reason}");

        RaiseDomainEvent(new PaymentRefundedEvent(Id, OrderId, Amount.Amount, reason));
    }

    private void RecordHistory(string description) =>
        _history.Add(PaymentHistoryEntry.Create(Id, description));
}

public sealed class PaymentHistoryEntry : Entity
{
    public Guid PaymentId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public DateTime OccurredAt { get; private set; }

    private PaymentHistoryEntry() { }

    public static PaymentHistoryEntry Create(Guid paymentId, string description) =>
        new()
        {
            PaymentId = paymentId,
            Description = description,
            OccurredAt = DateTime.UtcNow
        };
}
