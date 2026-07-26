using Mapster;
using OrderProcessing.Application.Features.Products.Queries;
using OrderProcessing.Domain.Entities.Products;

namespace OrderProcessing.Application.Mapping;

public sealed class ProductMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Product, ProductDto>()
            .MapWith(product => new ProductDto(
                product.Id,
                product.Name,
                product.Description,
                product.Sku.Value,
                product.Price.Amount,
                product.Price.Currency,
                product.Status.ToString(),
                product.CreatedAt,
                product.Images.Select(i => new ProductImageDto(i.Id, i.Url, i.DisplayOrder)).ToList()));

        config.NewConfig<ProductImage, ProductImageDto>()
            .MapWith(image => new ProductImageDto(image.Id, image.Url, image.DisplayOrder));
    }
}
