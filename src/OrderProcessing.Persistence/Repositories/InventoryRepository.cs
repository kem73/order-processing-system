using Microsoft.EntityFrameworkCore;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Domain.Entities.Inventory;

namespace OrderProcessing.Persistence.Repositories;

public sealed class InventoryRepository(ApplicationDbContext context) : IInventoryRepository
{
    public async Task<InventoryItem?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default) =>
        await context.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId, cancellationToken);

    public async Task<InventoryItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.InventoryItems.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task AddAsync(InventoryItem item, CancellationToken cancellationToken = default) =>
        await context.InventoryItems.AddAsync(item, cancellationToken);

    public async Task<IReadOnlyList<InventoryHistory>> GetHistoryAsync(Guid inventoryItemId, CancellationToken cancellationToken = default) =>
        await context.InventoryHistory.AsNoTracking()
            .Where(h => h.InventoryItemId == inventoryItemId)
            .OrderByDescending(h => h.OccurredAt)
            .ToListAsync(cancellationToken);
}
