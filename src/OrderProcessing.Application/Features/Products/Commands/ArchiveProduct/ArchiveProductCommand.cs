using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Constants;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Products.Commands.ArchiveProduct;

public sealed record ArchiveProductCommand(Guid Id) : IRequest<Result>;

public sealed class ArchiveProductCommandValidator : AbstractValidator<ArchiveProductCommand>
{
    public ArchiveProductCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ArchiveProductCommandHandler(IProductRepository productRepository, IUnitOfWork unitOfWork, ICacheService cacheService)
    : IRequestHandler<ArchiveProductCommand, Result>
{
    public async Task<Result> Handle(ArchiveProductCommand request, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null)
            return Result.Failure(Error.NotFound("Product.NotFound", "Product not found."));

        product.Archive();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveAsync(CacheKeys.Product(request.Id), cancellationToken);
        await cacheService.RemoveByPrefixAsync(CacheKeys.ProductsPrefix, cancellationToken);

        return Result.Success();
    }
}
