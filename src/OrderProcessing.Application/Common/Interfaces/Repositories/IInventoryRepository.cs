using OrderProcessing.Domain.Entities.Inventory;

namespace OrderProcessing.Application.Common.Interfaces.Repositories;

public interface IInventoryRepository
{
    Task<InventoryItem?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<InventoryItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(InventoryItem item, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InventoryHistory>> GetHistoryAsync(Guid inventoryItemId, CancellationToken cancellationToken = default);
}
