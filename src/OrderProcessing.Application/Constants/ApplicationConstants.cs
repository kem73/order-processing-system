namespace OrderProcessing.Application.Constants;

public static class CacheKeys
{
    public const string ProductsPrefix = "products:";
    public static string Product(Guid id) => $"product:{id}";
    public static string Inventory(Guid productId) => $"inventory:{productId}";
}

public static class Permissions
{
    public const string InventoryManage = "inventory:manage";
    public const string PaymentsRefund = "payments:refund";
    public const string OrdersManage = "orders:manage";
}

public static class Defaults
{
    public const string Currency = "USD";
    public const int PageSize = 20;
}
