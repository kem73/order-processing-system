namespace OrderProcessing.Api.Contracts.Requests.Orders;

public sealed record CreateOrderRequest(AddressRequest? ShippingAddress);
public sealed record AddItemRequest(Guid ProductId, int Quantity);
public sealed record UpdateQuantityRequest(int Quantity);
public sealed record CancelOrderRequest(string Reason);
public sealed record ShipOrderRequest(string TrackingNumber);
public sealed record AddressRequest(string Street, string City, string State, string PostalCode, string Country);

public sealed record SearchOrdersRequest(
    Guid? CustomerId, string? Status, string? SearchTerm,
    int Page = 1, int PageSize = 20,
    string SortBy = "createdAt", bool SortDescending = true);
