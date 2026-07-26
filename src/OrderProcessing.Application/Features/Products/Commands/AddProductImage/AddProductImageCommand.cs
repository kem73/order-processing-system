using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Constants;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Products.Commands.AddProductImage;

public sealed record AddProductImageCommand(Guid ProductId, string Url, int DisplayOrder) : IRequest<Result<Guid>>;

public sealed class AddProductImageCommandHandler(
    IProductRepository productRepository,
    IUnitOfWork unitOfWork,
    ICacheService cacheService)
    : IRequestHandler<AddProductImageCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(AddProductImageCommand request, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken);
        if (product is null)
            return Result.Failure<Guid>(Error.NotFound("Product.NotFound", "Product not found."));

        if (product.Status == Domain.Enums.ProductStatus.Archived)
            return Result.Failure<Guid>(Error.Validation("Product.Archived", "Cannot add images to archived products."));

        product.AddImage(request.Url, request.DisplayOrder);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveAsync(CacheKeys.Product(request.ProductId), cancellationToken);
        await cacheService.RemoveByPrefixAsync(CacheKeys.ProductsPrefix, cancellationToken);

        var image = product.Images.OrderByDescending(i => i.DisplayOrder).First();
        return Result.Success(image.Id);
    }
}
