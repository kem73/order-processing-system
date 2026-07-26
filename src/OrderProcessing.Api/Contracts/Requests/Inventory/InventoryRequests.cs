namespace OrderProcessing.Api.Contracts.Requests.Inventory;

public sealed record AdjustStockRequest(Guid ProductId, int NewQuantity, string Reason);
public sealed record ReserveStockRequest(Guid ProductId, int Quantity, Guid OrderId);
public sealed record ReleaseStockRequest(Guid ProductId, int Quantity, Guid OrderId);
