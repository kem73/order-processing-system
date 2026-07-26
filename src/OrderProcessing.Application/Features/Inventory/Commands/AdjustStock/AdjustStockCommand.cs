using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Constants;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Inventory.Commands.AdjustStock;

public sealed record AdjustStockCommand(Guid ProductId, int NewQuantity, string Reason) : IRequest<Result>;

public sealed class AdjustStockCommandValidator : AbstractValidator<AdjustStockCommand>
{
    public AdjustStockCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.NewQuantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class AdjustStockCommandHandler(IInventoryRepository inventoryRepository, IUnitOfWork unitOfWork, ICacheService cacheService)
    : IRequestHandler<AdjustStockCommand, Result>
{
    public async Task<Result> Handle(AdjustStockCommand request, CancellationToken cancellationToken)
    {
        var inventory = await inventoryRepository.GetByProductIdAsync(request.ProductId, cancellationToken);
        if (inventory is null)
            return Result.Failure(Error.NotFound("Inventory.NotFound", "Inventory not found for product."));

        try
        {
            inventory.Adjust(request.NewQuantity, request.Reason);
        }
        catch (Domain.Exceptions.BusinessRuleViolationException ex)
        {
            return Result.Failure(Error.Validation(ex.Code, ex.Message));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveAsync(CacheKeys.Inventory(request.ProductId), cancellationToken);

        return Result.Success();
    }
}
