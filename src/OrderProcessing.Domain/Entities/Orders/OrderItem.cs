using OrderProcessing.Domain.ValueObjects;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.Entities.Orders;

public sealed class OrderItem : Entity
{
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public ProductSku Sku { get; private set; } = null!;
    public Money UnitPrice { get; private set; } = null!;
    public int Quantity { get; private set; }
    public Money LineTotal => UnitPrice.Multiply(Quantity);

    private OrderItem() { }

    public static OrderItem Create(Guid orderId, Guid productId, string productName, ProductSku sku, Money unitPrice, int quantity) =>
        new()
        {
            OrderId = orderId,
            ProductId = productId,
            ProductName = productName,
            Sku = sku,
            UnitPrice = unitPrice,
            Quantity = quantity
        };

    internal void UpdateQuantity(int quantity) => Quantity = quantity;
}
