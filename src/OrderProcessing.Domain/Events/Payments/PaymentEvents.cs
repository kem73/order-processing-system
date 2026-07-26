using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.Events;

public sealed record PaymentSucceededEvent(Guid PaymentId, Guid OrderId, decimal Amount, string PaymentReference) : DomainEventBase;
public sealed record PaymentFailedEvent(Guid PaymentId, Guid OrderId, decimal Amount, string Reason) : DomainEventBase;
public sealed record PaymentRefundedEvent(Guid PaymentId, Guid OrderId, decimal Amount, string Reason) : DomainEventBase;
