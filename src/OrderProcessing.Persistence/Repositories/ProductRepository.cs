using Microsoft.EntityFrameworkCore;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Specifications.Products;
using OrderProcessing.Domain.Entities.Products;
using OrderProcessing.Domain.Enums;
using OrderProcessing.Persistence.CompiledQueries;
using OrderProcessing.Persistence.Specifications;

namespace OrderProcessing.Persistence.Repositories;

public sealed class ProductRepository(ApplicationDbContext context) : IProductRepository
{
    public async Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await ProductCompiledQueries.GetByIdWithImages(context, id);

    public async Task<Product?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default) =>
        await ProductCompiledQueries.GetBySku(context, sku.ToUpperInvariant());

    public async Task AddAsync(Product product, CancellationToken cancellationToken = default) =>
        await context.Products.AddAsync(product, cancellationToken);

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> SearchAsync(
        string? searchTerm, string? status, int page, int pageSize, string sortBy, bool sortDescending,
        CancellationToken cancellationToken = default)
    {
        var query = context.Products.AsNoTracking().Include(p => p.Images).AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var tsQuery = searchTerm.Trim().Replace(' ', '&');
            query = query.Where(p =>
                EF.Functions.ToTsVector("english", p.Name + " " + p.Description)
                    .Matches(EF.Functions.ToTsQuery("english", tsQuery)) ||
                EF.Functions.ILike(p.Sku.Value, $"%{searchTerm}%"));
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ProductStatus>(status, true, out var productStatus))
            query = SpecificationEvaluator.Apply(query, new ProductByStatusSpecification(productStatus));

        var totalCount = await query.CountAsync(cancellationToken);

        query = sortBy.ToLowerInvariant() switch
        {
            "price" => sortDescending ? query.OrderByDescending(p => p.Price.Amount) : query.OrderBy(p => p.Price.Amount),
            "createdat" => sortDescending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _ => sortDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name)
        };

        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }
}
