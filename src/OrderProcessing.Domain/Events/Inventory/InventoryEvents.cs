using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.Events;

public sealed record InventoryReservedEvent(Guid InventoryItemId, Guid ProductId, Guid OrderId, int Quantity) : DomainEventBase;
public sealed record InventoryReleasedEvent(Guid InventoryItemId, Guid ProductId, Guid OrderId, int Quantity) : DomainEventBase;
