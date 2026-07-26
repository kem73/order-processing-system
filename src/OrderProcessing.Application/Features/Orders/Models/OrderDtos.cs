namespace OrderProcessing.Application.Features.Orders.Models;

public sealed record AddressDto(string Street, string City, string State, string PostalCode, string Country);

public sealed record OrderItemDto(
    Guid Id, Guid ProductId, string ProductName, string Sku,
    decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed record OrderDto(
    Guid Id, string OrderNumber, Guid CustomerId, string Status,
    decimal SubTotal, decimal TaxAmount, decimal TotalAmount, string Currency,
    AddressDto? ShippingAddress, IReadOnlyList<OrderItemDto> Items,
    DateTime CreatedAt, DateTime? ConfirmedAt, DateTime? PaidAt, DateTime? ShippedAt, DateTime? DeliveredAt);
