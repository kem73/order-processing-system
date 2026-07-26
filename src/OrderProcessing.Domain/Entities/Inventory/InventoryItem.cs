using OrderProcessing.Domain.Enums;
using OrderProcessing.Domain.Events;
using OrderProcessing.Domain.Exceptions;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.Entities.Inventory;

public sealed class InventoryItem : AggregateRoot, IAuditableEntity
{
    public Guid ProductId { get; private set; }
    public int QuantityOnHand { get; private set; }
    public int QuantityReserved { get; private set; }
    public int AvailableQuantity => QuantityOnHand - QuantityReserved;
    public uint RowVersion { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string? CreatedBy { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public string? UpdatedBy { get; private set; }

    private readonly List<InventoryHistory> _history = [];
    public IReadOnlyCollection<InventoryHistory> History => _history.AsReadOnly();

    private InventoryItem() { }

    public static InventoryItem Create(Guid productId, int initialQuantity)
    {
        if (initialQuantity < 0)
            throw new BusinessRuleViolationException("Inventory.Negative", "Inventory cannot be negative.");

        var item = new InventoryItem
        {
            ProductId = productId,
            QuantityOnHand = initialQuantity,
            QuantityReserved = 0,
            CreatedAt = DateTime.UtcNow
        };

        item.RecordHistory(InventoryChangeType.Restock, initialQuantity, 0, initialQuantity, "Initial stock");
        return item;
    }

    public void Reserve(int quantity, Guid orderId)
    {
        if (quantity <= 0)
            throw new BusinessRuleViolationException("Inventory.InvalidQuantity", "Reservation quantity must be positive.");

        if (AvailableQuantity < quantity)
            throw new BusinessRuleViolationException("Inventory.InsufficientStock",
                $"Cannot reserve {quantity} units. Available: {AvailableQuantity}.");

        var previousAvailable = AvailableQuantity;
        QuantityReserved += quantity;
        UpdatedAt = DateTime.UtcNow;

        RecordHistory(InventoryChangeType.Reservation, quantity, previousAvailable, AvailableQuantity,
            $"Reserved for order {orderId}", orderId);

        RaiseDomainEvent(new InventoryReservedEvent(Id, ProductId, orderId, quantity));
    }

    public void Release(int quantity, Guid orderId)
    {
        if (quantity <= 0)
            throw new BusinessRuleViolationException("Inventory.InvalidQuantity", "Release quantity must be positive.");

        if (QuantityReserved < quantity)
            throw new BusinessRuleViolationException("Inventory.InvalidRelease",
                $"Cannot release {quantity} units. Reserved: {QuantityReserved}.");

        var previousAvailable = AvailableQuantity;
        QuantityReserved -= quantity;
        UpdatedAt = DateTime.UtcNow;

        RecordHistory(InventoryChangeType.Release, quantity, previousAvailable, AvailableQuantity,
            $"Released from order {orderId}", orderId);

        RaiseDomainEvent(new InventoryReleasedEvent(Id, ProductId, orderId, quantity));
    }

    public void Adjust(int newQuantity, string reason)
    {
        if (newQuantity < 0)
            throw new BusinessRuleViolationException("Inventory.Negative", "Inventory cannot be negative.");

        if (newQuantity < QuantityReserved)
            throw new BusinessRuleViolationException("Inventory.BelowReserved",
                "Quantity on hand cannot be less than reserved quantity.");

        var previousAvailable = AvailableQuantity;
        var delta = newQuantity - QuantityOnHand;
        QuantityOnHand = newQuantity;
        UpdatedAt = DateTime.UtcNow;

        RecordHistory(InventoryChangeType.Adjustment, delta, previousAvailable, AvailableQuantity, reason);
    }

    public void DeductShipped(int quantity, Guid orderId)
    {
        if (quantity <= 0)
            throw new BusinessRuleViolationException("Inventory.InvalidQuantity", "Shipment quantity must be positive.");

        if (QuantityReserved < quantity)
            throw new BusinessRuleViolationException("Inventory.InvalidShipment",
                $"Cannot ship {quantity} units. Reserved: {QuantityReserved}.");

        var previousAvailable = AvailableQuantity;
        QuantityOnHand -= quantity;
        QuantityReserved -= quantity;
        UpdatedAt = DateTime.UtcNow;

        RecordHistory(InventoryChangeType.Shipment, -quantity, previousAvailable, AvailableQuantity,
            $"Shipped for order {orderId}", orderId);
    }

    private void RecordHistory(InventoryChangeType changeType, int quantityChanged, int previousAvailable,
        int newAvailable, string reason, Guid? orderId = null)
    {
        _history.Add(InventoryHistory.Create(Id, changeType, quantityChanged, previousAvailable, newAvailable, reason, orderId));
    }
}

public sealed class InventoryHistory : Entity
{
    public Guid InventoryItemId { get; private set; }
    public InventoryChangeType ChangeType { get; private set; }
    public int QuantityChanged { get; private set; }
    public int PreviousAvailable { get; private set; }
    public int NewAvailable { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid? OrderId { get; private set; }
    public DateTime OccurredAt { get; private set; }

    private InventoryHistory() { }

    public static InventoryHistory Create(Guid inventoryItemId, InventoryChangeType changeType, int quantityChanged,
        int previousAvailable, int newAvailable, string reason, Guid? orderId = null) =>
        new()
        {
            InventoryItemId = inventoryItemId,
            ChangeType = changeType,
            QuantityChanged = quantityChanged,
            PreviousAvailable = previousAvailable,
            NewAvailable = newAvailable,
            Reason = reason,
            OrderId = orderId,
            OccurredAt = DateTime.UtcNow
        };
}
