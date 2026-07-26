using OrderProcessing.Domain.Entities.Orders;

namespace OrderProcessing.Application.Common.Interfaces.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken cancellationToken = default);
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Order> Items, int TotalCount)> SearchAsync(
        Guid? customerId, string? status, string? searchTerm, int page, int pageSize,
        string sortBy = "createdAt", bool sortDescending = true,
        CancellationToken cancellationToken = default);
}
