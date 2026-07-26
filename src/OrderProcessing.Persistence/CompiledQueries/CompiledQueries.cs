using Microsoft.EntityFrameworkCore;
using OrderProcessing.Domain.Entities.Products;
using OrderProcessing.Persistence;

namespace OrderProcessing.Persistence.CompiledQueries;

public static class ProductCompiledQueries
{
    public static readonly Func<ApplicationDbContext, Guid, Task<Product?>> GetByIdWithImages =
        EF.CompileAsyncQuery((ApplicationDbContext context, Guid id) =>
            context.Products.AsSplitQuery()
                .Include(p => p.Images)
                .FirstOrDefault(p => p.Id == id));

    public static readonly Func<ApplicationDbContext, string, Task<Product?>> GetBySku =
        EF.CompileAsyncQuery((ApplicationDbContext context, string sku) =>
            context.Products.FirstOrDefault(p => p.Sku.Value == sku));
}

public static class OrderCompiledQueries
{
    public static readonly Func<ApplicationDbContext, Guid, Task<Domain.Entities.Orders.Order?>> GetByIdWithItems =
        EF.CompileAsyncQuery((ApplicationDbContext context, Guid id) =>
            context.Orders.AsSplitQuery()
                .Include(o => o.Items)
                .FirstOrDefault(o => o.Id == id));
}
