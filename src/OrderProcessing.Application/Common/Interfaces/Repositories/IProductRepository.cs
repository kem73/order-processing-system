using OrderProcessing.Domain.Entities.Products;

namespace OrderProcessing.Application.Common.Interfaces.Repositories;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Product?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default);
    Task AddAsync(Product product, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Product> Items, int TotalCount)> SearchAsync(
        string? searchTerm, string? status, int page, int pageSize, string sortBy, bool sortDescending,
        CancellationToken cancellationToken = default);
}
