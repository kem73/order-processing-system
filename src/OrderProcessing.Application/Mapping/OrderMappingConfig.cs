using Mapster;
using OrderProcessing.Application.Features.Orders.Models;
using OrderProcessing.Domain.Entities.Orders;

namespace OrderProcessing.Application.Mapping;

public sealed class OrderMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Order, OrderDto>()
            .MapWith(order => new OrderDto(
                order.Id,
                order.OrderNumber.Value,
                order.CustomerId,
                order.Status.ToString(),
                order.SubTotal.Amount,
                order.TaxAmount.Amount,
                order.TotalAmount.Amount,
                order.TotalAmount.Currency,
                order.ShippingAddress is null ? null : new AddressDto(
                    order.ShippingAddress.Street, order.ShippingAddress.City,
                    order.ShippingAddress.State, order.ShippingAddress.PostalCode,
                    order.ShippingAddress.Country),
                order.Items.Select(i => new OrderItemDto(
                    i.Id, i.ProductId, i.ProductName, i.Sku.Value,
                    i.UnitPrice.Amount, i.Quantity, i.LineTotal.Amount)).ToList(),
                order.CreatedAt,
                order.ConfirmedAt,
                order.PaidAt,
                order.ShippedAt,
                order.DeliveredAt));

        config.NewConfig<OrderItem, OrderItemDto>()
            .MapWith(item => new OrderItemDto(
                item.Id, item.ProductId, item.ProductName, item.Sku.Value,
                item.UnitPrice.Amount, item.Quantity, item.LineTotal.Amount));
    }
}
