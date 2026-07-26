using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Constants;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Inventory.Commands.ReleaseStock;

public sealed record ReleaseStockCommand(Guid ProductId, int Quantity, Guid OrderId) : IRequest<Result>;

public sealed class ReleaseStockCommandValidator : AbstractValidator<ReleaseStockCommand>
{
    public ReleaseStockCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class ReleaseStockCommandHandler(
    IInventoryRepository inventoryRepository,
    IUnitOfWork unitOfWork,
    ICacheService cacheService,
    IDomainEventDispatcher domainEventDispatcher)
    : IRequestHandler<ReleaseStockCommand, Result>
{
    public async Task<Result> Handle(ReleaseStockCommand request, CancellationToken cancellationToken)
    {
        var inventory = await inventoryRepository.GetByProductIdAsync(request.ProductId, cancellationToken);
        if (inventory is null)
            return Result.Failure(Error.NotFound("Inventory.NotFound", "Inventory not found for product."));

        try
        {
            inventory.Release(request.Quantity, request.OrderId);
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
