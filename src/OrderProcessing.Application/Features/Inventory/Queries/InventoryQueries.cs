using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Constants;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Inventory.Queries;

public sealed record InventoryDto(
    Guid Id, Guid ProductId, int QuantityOnHand, int QuantityReserved, int AvailableQuantity, uint RowVersion);

public sealed record InventoryHistoryDto(
    Guid Id, string ChangeType, int QuantityChanged, int PreviousAvailable, int NewAvailable,
    string Reason, Guid? OrderId, DateTime OccurredAt);

public sealed record GetInventoryQuery(Guid ProductId) : IRequest<Result<InventoryDto>>;

public sealed class GetInventoryQueryHandler(IInventoryRepository inventoryRepository, ICacheService cacheService)
    : IRequestHandler<GetInventoryQuery, Result<InventoryDto>>
{
    public async Task<Result<InventoryDto>> Handle(GetInventoryQuery request, CancellationToken cancellationToken)
    {
        var cacheKey = CacheKeys.Inventory(request.ProductId);
        var cached = await cacheService.GetAsync<InventoryDto>(cacheKey, cancellationToken);
        if (cached is not null)
            return Result.Success(cached);

        var inventory = await inventoryRepository.GetByProductIdAsync(request.ProductId, cancellationToken);
        if (inventory is null)
            return Result.Failure<InventoryDto>(Error.NotFound("Inventory.NotFound", "Inventory not found."));

        var dto = new InventoryDto(inventory.Id, inventory.ProductId, inventory.QuantityOnHand,
            inventory.QuantityReserved, inventory.AvailableQuantity, inventory.RowVersion);

        await cacheService.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(5), cancellationToken);
        return Result.Success(dto);
    }
}

public sealed record GetInventoryHistoryQuery(Guid InventoryItemId) : IRequest<Result<IReadOnlyList<InventoryHistoryDto>>>;

public sealed class GetInventoryHistoryQueryHandler(IInventoryRepository inventoryRepository)
    : IRequestHandler<GetInventoryHistoryQuery, Result<IReadOnlyList<InventoryHistoryDto>>>
{
    public async Task<Result<IReadOnlyList<InventoryHistoryDto>>> Handle(GetInventoryHistoryQuery request, CancellationToken cancellationToken)
    {
        var history = await inventoryRepository.GetHistoryAsync(request.InventoryItemId, cancellationToken);
        var dtos = history.Select(h => new InventoryHistoryDto(
            h.Id, h.ChangeType.ToString(), h.QuantityChanged, h.PreviousAvailable,
            h.NewAvailable, h.Reason, h.OrderId, h.OccurredAt)).ToList();

        return Result.Success<IReadOnlyList<InventoryHistoryDto>>(dtos);
    }
}
