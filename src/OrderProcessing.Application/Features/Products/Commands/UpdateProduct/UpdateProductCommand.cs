using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Constants;
using OrderProcessing.Domain.ValueObjects;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Products.Commands.UpdateProduct;

public sealed record UpdateProductCommand(Guid Id, string Name, string Description, decimal Price, string Currency = "USD")
    : IRequest<Result>;

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateProductCommandHandler(IProductRepository productRepository, IUnitOfWork unitOfWork, ICacheService cacheService)
    : IRequestHandler<UpdateProductCommand, Result>
{
    public async Task<Result> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null)
            return Result.Failure(Error.NotFound("Product.NotFound", "Product not found."));

        var priceResult = Money.Create(request.Price, request.Currency);
        if (priceResult.IsFailure) return Result.Failure(priceResult.Error);

        product.Update(request.Name, request.Description, priceResult.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveAsync(CacheKeys.Product(request.Id), cancellationToken);
        await cacheService.RemoveByPrefixAsync(CacheKeys.ProductsPrefix, cancellationToken);

        return Result.Success();
    }
}
