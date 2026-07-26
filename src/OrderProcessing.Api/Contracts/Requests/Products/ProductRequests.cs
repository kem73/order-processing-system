namespace OrderProcessing.Api.Contracts.Requests.Products;

public sealed record CreateProductRequest(string Name, string Description, string Sku, decimal Price, string Currency = "USD");
public sealed record UpdateProductRequest(string Name, string Description, decimal Price, string Currency = "USD");
public sealed record AddProductImageRequest(string Url, int DisplayOrder);

public sealed record SearchProductsRequest(
    string? SearchTerm, string? Status,
    int Page = 1, int PageSize = 20,
    string SortBy = "name", bool SortDescending = false);
