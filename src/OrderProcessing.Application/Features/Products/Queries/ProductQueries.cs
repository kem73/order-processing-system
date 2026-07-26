using MapsterMapper;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Common.Models;
using OrderProcessing.Application.Constants;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Products.Queries;

public sealed record ProductDto(
    Guid Id, string Name, string Description, string Sku, decimal Price, string Currency,
    string Status, DateTime CreatedAt, IReadOnlyList<ProductImageDto> Images);

public sealed record ProductImageDto(Guid Id, string Url, int DisplayOrder);

public sealed record GetProductQuery(Guid Id) : IRequest<Result<ProductDto>>;

public sealed class GetProductQueryHandler(IProductRepository productRepository, ICacheService cacheService, IMapper mapper)
    : IRequestHandler<GetProductQuery, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> Handle(GetProductQuery request, CancellationToken cancellationToken)
    {
        var cacheKey = CacheKeys.Product(request.Id);
        var cached = await cacheService.GetAsync<ProductDto>(cacheKey, cancellationToken);
        if (cached is not null)
            return Result.Success(cached);

        var product = await productRepository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null)
            return Result.Failure<ProductDto>(Error.NotFound("Product.NotFound", "Product not found."));

        var dto = mapper.Map<ProductDto>(product);
        await cacheService.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(15), cancellationToken);
        return Result.Success(dto);
    }
}

public sealed record SearchProductsQuery(
    string? SearchTerm, string? Status, int Page = 1, int PageSize = 20,
    string SortBy = "name", bool SortDescending = false) : IRequest<Result<PaginatedList<ProductDto>>>;

public sealed class SearchProductsQueryHandler(IProductRepository productRepository, IMapper mapper)
    : IRequestHandler<SearchProductsQuery, Result<PaginatedList<ProductDto>>>
{
    public async Task<Result<PaginatedList<ProductDto>>> Handle(SearchProductsQuery request, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await productRepository.SearchAsync(
            request.SearchTerm, request.Status, request.Page, request.PageSize,
            request.SortBy, request.SortDescending, cancellationToken);

        var dtos = items.Select(p => mapper.Map<ProductDto>(p)).ToList();
        return Result.Success(PaginatedList<ProductDto>.Create(dtos, totalCount, request.Page, request.PageSize));
    }
}
