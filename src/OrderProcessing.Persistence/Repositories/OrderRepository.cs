using Microsoft.EntityFrameworkCore;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Domain.Entities.Orders;
using OrderProcessing.Domain.Enums;
using OrderProcessing.Persistence.CompiledQueries;

namespace OrderProcessing.Persistence.Repositories;

public sealed class OrderRepository(ApplicationDbContext context) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await OrderCompiledQueries.GetByIdWithItems(context, id);

    public async Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken cancellationToken = default) =>
        await context.Orders.AsSplitQuery().Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber.Value == orderNumber.ToUpperInvariant(), cancellationToken);

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default) =>
        await context.Orders.AddAsync(order, cancellationToken);

    public async Task<(IReadOnlyList<Order> Items, int TotalCount)> SearchAsync(
        Guid? customerId, string? status, string? searchTerm, int page, int pageSize,
        string sortBy = "createdAt", bool sortDescending = true,
        CancellationToken cancellationToken = default)
    {
        var query = context.Orders.AsNoTracking().Include(o => o.Items).AsQueryable();

        if (customerId.HasValue)
            query = query.Where(o => o.CustomerId == customerId.Value);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OrderStatus>(status, true, out var orderStatus))
            query = query.Where(o => o.Status == orderStatus);

        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(o => EF.Functions.ILike(o.OrderNumber.Value, $"%{searchTerm}%"));

        query = ApplySorting(query, sortBy, sortDescending);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    private static IQueryable<Order> ApplySorting(IQueryable<Order> query, string sortBy, bool sortDescending) =>
        sortBy.ToLowerInvariant() switch
        {
            "ordernumber" => sortDescending
                ? query.OrderByDescending(o => o.OrderNumber.Value)
                : query.OrderBy(o => o.OrderNumber.Value),
            "status" => sortDescending
                ? query.OrderByDescending(o => o.Status)
                : query.OrderBy(o => o.Status),
            "total" => sortDescending
                ? query.OrderByDescending(o => o.TotalAmount.Amount)
                : query.OrderBy(o => o.TotalAmount.Amount),
            "confirmedat" => sortDescending
                ? query.OrderByDescending(o => o.ConfirmedAt)
                : query.OrderBy(o => o.ConfirmedAt),
            _ => sortDescending
                ? query.OrderByDescending(o => o.CreatedAt)
                : query.OrderBy(o => o.CreatedAt)
        };
}
