using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.Events;

public sealed record OrderCreatedEvent(Guid OrderId, string OrderNumber, Guid CustomerId) : DomainEventBase;
public sealed record OrderSubmittedEvent(Guid OrderId, string OrderNumber, Guid CustomerId) : DomainEventBase;
public sealed record OrderConfirmedEvent(Guid OrderId, string OrderNumber, Guid CustomerId, decimal TotalAmount) : DomainEventBase;
public sealed record OrderPackedEvent(Guid OrderId, string OrderNumber, Guid CustomerId) : DomainEventBase;
public sealed record OrderPaidEvent(Guid OrderId, string OrderNumber, Guid CustomerId, decimal TotalAmount, string PaymentReference) : DomainEventBase;
public sealed record OrderCancelledEvent(Guid OrderId, string OrderNumber, Guid CustomerId, string Reason) : DomainEventBase;
public sealed record OrderShippedEvent(Guid OrderId, string OrderNumber, Guid CustomerId, string TrackingNumber) : DomainEventBase;
public sealed record OrderDeliveredEvent(Guid OrderId, string OrderNumber, Guid CustomerId) : DomainEventBase;
public sealed record OrderRefundedEvent(Guid OrderId, string OrderNumber, Guid CustomerId, decimal Amount, string Reason) : DomainEventBase;
