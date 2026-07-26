using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Constants;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Inventory.Commands.ReserveStock;

public sealed record ReserveStockCommand(Guid ProductId, int Quantity, Guid OrderId) : IRequest<Result>;

public sealed class ReserveStockCommandValidator : AbstractValidator<ReserveStockCommand>
{
    public ReserveStockCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class ReserveStockCommandHandler(
    IInventoryRepository inventoryRepository,
    IUnitOfWork unitOfWork,
    ICacheService cacheService,
    IDomainEventDispatcher domainEventDispatcher)
    : IRequestHandler<ReserveStockCommand, Result>
{
    public async Task<Result> Handle(ReserveStockCommand request, CancellationToken cancellationToken)
    {
        var inventory = await inventoryRepository.GetByProductIdAsync(request.ProductId, cancellationToken);
        if (inventory is null)
            return Result.Failure(Error.NotFound("Inventory.NotFound", "Inventory not found for product."));

        try
        {
            inventory.Reserve(request.Quantity, request.OrderId);
        }
        catch (Domain.Exceptions.BusinessRuleViolationException ex)
        {
            return Result.Failure(Error.Validation(ex.Code, ex.Message));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await domainEventDispatcher.DispatchAsync(inventory.DomainEvents, cancellationToken);
        inventory.ClearDomainEvents();
        await cacheService.RemoveAsync(CacheKeys.Inventory(request.ProductId), cancellationToken);

        return Result.Success();
    }
}
