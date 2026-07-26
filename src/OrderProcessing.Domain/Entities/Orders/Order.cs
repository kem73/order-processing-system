using OrderProcessing.Domain.Enums;
using OrderProcessing.Domain.Events;
using OrderProcessing.Domain.Exceptions;
using OrderProcessing.Domain.ValueObjects;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.Entities.Orders;

public sealed class Order : AggregateRoot, IAuditableEntity
{
    public OrderNumber OrderNumber { get; private set; } = null!;
    public Guid CustomerId { get; private set; }
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;
    public Money SubTotal { get; private set; } = Money.Zero();
    public Money TaxAmount { get; private set; } = Money.Zero();
    public Money TotalAmount { get; private set; } = Money.Zero();
    public Address? ShippingAddress { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string? CreatedBy { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public string? UpdatedBy { get; private set; }
    public DateTime? ConfirmedAt { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public DateTime? ShippedAt { get; private set; }
    public DateTime? DeliveredAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }

    private readonly List<OrderItem> _items = [];
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    private Order() { }

    public static Order Create(Guid customerId, Address? shippingAddress = null)
    {
        var order = new Order
        {
            OrderNumber = OrderNumber.Generate(),
            CustomerId = customerId,
            Status = OrderStatus.Draft,
            ShippingAddress = shippingAddress,
            CreatedAt = DateTime.UtcNow
        };

        order.RaiseDomainEvent(new OrderCreatedEvent(order.Id, order.OrderNumber.Value, customerId));
        return order;
    }

    public void AddItem(Guid productId, string productName, ProductSku sku, Money unitPrice, int quantity)
    {
        EnsureModifiable();

        if (quantity <= 0)
            throw new BusinessRuleViolationException("Order.InvalidQuantity", "Quantity must be greater than zero.");

        var existingItem = _items.FirstOrDefault(i => i.ProductId == productId);
        if (existingItem is not null)
        {
            existingItem.UpdateQuantity(existingItem.Quantity + quantity);
        }
        else
        {
            _items.Add(OrderItem.Create(Id, productId, productName, sku, unitPrice, quantity));
        }

        RecalculateTotals();
        UpdatedAt = DateTime.UtcNow;
    }

    public void RemoveItem(Guid productId)
    {
        EnsureModifiable();

        var item = _items.FirstOrDefault(i => i.ProductId == productId)
            ?? throw new BusinessRuleViolationException("Order.ItemNotFound", "Order item not found.");

        _items.Remove(item);
        RecalculateTotals();
        UpdatedAt = DateTime.UtcNow;
    }

    public void ChangeQuantity(Guid productId, int newQuantity)
    {
        EnsureModifiable();

        if (newQuantity <= 0)
        {
            RemoveItem(productId);
            return;
        }

        var item = _items.FirstOrDefault(i => i.ProductId == productId)
            ?? throw new BusinessRuleViolationException("Order.ItemNotFound", "Order item not found.");

        item.UpdateQuantity(newQuantity);
        RecalculateTotals();
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetShippingAddress(Address address)
    {
        EnsureModifiable();
        ShippingAddress = address;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Submit()
    {
        if (Status != OrderStatus.Draft)
            throw new BusinessRuleViolationException("Order.InvalidStatus", "Only draft orders can be submitted.");

        if (!_items.Any())
            throw new BusinessRuleViolationException("Order.Empty", "Cannot submit an empty order.");

        Status = OrderStatus.Pending;
        UpdatedAt = DateTime.UtcNow;

        RaiseDomainEvent(new OrderSubmittedEvent(Id, OrderNumber.Value, CustomerId));
    }

    public void Confirm()
    {
        if (Status != OrderStatus.Draft && Status != OrderStatus.Pending)
            throw new BusinessRuleViolationException("Order.InvalidStatus", "Only draft or pending orders can be confirmed.");

        if (!_items.Any())
            throw new BusinessRuleViolationException("Order.Empty", "Cannot confirm an empty order.");

        Status = OrderStatus.Confirmed;
        ConfirmedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        RaiseDomainEvent(new OrderConfirmedEvent(Id, OrderNumber.Value, CustomerId, TotalAmount.Amount));
    }

    public void MarkAsPaid(string paymentReference)
    {
        if (Status == OrderStatus.Paid)
            throw new BusinessRuleViolationException("Order.AlreadyPaid", "Order has already been paid.");

        if (Status != OrderStatus.Confirmed)
            throw new BusinessRuleViolationException("Order.InvalidStatus", "Only confirmed orders can be paid.");

        Status = OrderStatus.Paid;
        PaidAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        RaiseDomainEvent(new OrderPaidEvent(Id, OrderNumber.Value, CustomerId, TotalAmount.Amount, paymentReference));
    }

    public void MarkAsPacked()
    {
        if (Status != OrderStatus.Paid)
            throw new BusinessRuleViolationException("Order.InvalidStatus", "Only paid orders can be packed.");

        Status = OrderStatus.Packed;
        UpdatedAt = DateTime.UtcNow;

        RaiseDomainEvent(new OrderPackedEvent(Id, OrderNumber.Value, CustomerId));
    }

    public void Ship(string trackingNumber)
    {
        if (Status == OrderStatus.Shipped || Status == OrderStatus.Delivered)
            throw new BusinessRuleViolationException("Order.AlreadyShipped", "Order has already been shipped.");

        if (Status != OrderStatus.Paid && Status != OrderStatus.Packed)
            throw new BusinessRuleViolationException("Order.Unpaid", "Cannot ship unpaid orders.");

        Status = OrderStatus.Shipped;
        ShippedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        RaiseDomainEvent(new OrderShippedEvent(Id, OrderNumber.Value, CustomerId, trackingNumber));
    }

    public void Deliver()
    {
        if (Status != OrderStatus.Shipped)
            throw new BusinessRuleViolationException("Order.InvalidStatus", "Only shipped orders can be delivered.");

        Status = OrderStatus.Delivered;
        DeliveredAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        RaiseDomainEvent(new OrderDeliveredEvent(Id, OrderNumber.Value, CustomerId));
    }

    public void Cancel(string reason)
    {
        if (Status == OrderStatus.Delivered)
            throw new BusinessRuleViolationException("Order.Delivered", "Cannot cancel delivered orders.");

        if (Status == OrderStatus.Cancelled)
            throw new BusinessRuleViolationException("Order.AlreadyCancelled", "Order is already cancelled.");

        if (Status == OrderStatus.Paid || Status == OrderStatus.Packed || Status == OrderStatus.Shipped)
            throw new BusinessRuleViolationException("Order.CannotCancel", "Paid or in-progress orders require refund process.");

        Status = OrderStatus.Cancelled;
        CancelledAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        RaiseDomainEvent(new OrderCancelledEvent(Id, OrderNumber.Value, CustomerId, reason));
    }

    public void Refund(string reason)
    {
        if (Status != OrderStatus.Paid && Status != OrderStatus.Packed)
            throw new BusinessRuleViolationException("Order.NotPaid", "Refund only applies to paid orders.");

        Status = OrderStatus.Refunded;
        UpdatedAt = DateTime.UtcNow;

        RaiseDomainEvent(new OrderRefundedEvent(Id, OrderNumber.Value, CustomerId, TotalAmount.Amount, reason));
    }

    public bool IsModifiable => Status is OrderStatus.Draft or OrderStatus.Pending;

    private void EnsureModifiable()
    {
        if (!IsModifiable)
            throw new BusinessRuleViolationException("Order.Immutable", "Cannot modify paid or confirmed orders.");
    }

    private void RecalculateTotals()
    {
        var currency = _items.FirstOrDefault()?.UnitPrice.Currency ?? "USD";
        var subTotal = _items.Aggregate(Money.Zero(currency), (acc, item) => acc.Add(item.LineTotal));
        SubTotal = subTotal;
        TaxAmount = Money.Create(subTotal.Amount * 0.1m, currency).Value;
        TotalAmount = SubTotal.Add(TaxAmount);
    }
}
