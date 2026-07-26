using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Constants;
using OrderProcessing.Domain.Entities.Inventory;
using OrderProcessing.Domain.Entities.Products;
using OrderProcessing.Domain.ValueObjects;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Products.Commands.CreateProduct;

public sealed record CreateProductCommand(string Name, string Description, string Sku, decimal Price, string Currency = "USD")
    : IRequest<Result<Guid>>;

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateProductCommandHandler(
    IProductRepository productRepository,
    IInventoryRepository inventoryRepository,
    IUnitOfWork unitOfWork,
    ICacheService cacheService)
    : IRequestHandler<CreateProductCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var skuResult = ProductSku.Create(request.Sku);
        if (skuResult.IsFailure) return Result.Failure<Guid>(skuResult.Error);

        if (await productRepository.GetBySkuAsync(skuResult.Value.Value, cancellationToken) is not null)
            return Result.Failure<Guid>(Error.Conflict("Product.SkuExists", "SKU must be unique."));

        var priceResult = Money.Create(request.Price, request.Currency);
        if (priceResult.IsFailure) return Result.Failure<Guid>(priceResult.Error);

        var product = Product.Create(request.Name, request.Description, skuResult.Value, priceResult.Value);
        await productRepository.AddAsync(product, cancellationToken);

        var inventory = InventoryItem.Create(product.Id, 0);
        await inventoryRepository.AddAsync(inventory, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveByPrefixAsync(CacheKeys.ProductsPrefix, cancellationToken);

        return Result.Success(product.Id);
    }
}
