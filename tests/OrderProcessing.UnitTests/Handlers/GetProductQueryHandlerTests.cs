using FluentAssertions;
using Mapster;
using MapsterMapper;
using Moq;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Features.Products.Queries;
using OrderProcessing.Application.Mapping;
using OrderProcessing.Domain.Entities.Products;
using OrderProcessing.Domain.ValueObjects;

namespace OrderProcessing.UnitTests.Handlers;

public class GetProductQueryHandlerTests
{
    private static IMapper CreateMapper()
    {
        var config = new TypeAdapterConfig();
        new ProductMappingConfig().Register(config);
        return new Mapper(config);
    }

    [Fact]
    public async Task Handle_ReturnsFromCache_WhenCached()
    {
        var productId = Guid.NewGuid();
        var dto = new ProductDto(productId, "Cached", "Desc", "SKU", 10m, "USD", "Active", DateTime.UtcNow, []);
        var cache = new Mock<ICacheService>();
        cache.Setup(c => c.GetAsync<ProductDto>($"product:{productId}", It.IsAny<CancellationToken>())).ReturnsAsync(dto);

        var repository = new Mock<IProductRepository>();
        var handler = new GetProductQueryHandler(repository.Object, cache.Object, CreateMapper());

        var result = await handler.Handle(new GetProductQuery(productId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Cached");
        repository.Verify(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_MapsFromRepository_WhenNotCached()
    {
        var product = Product.Create("Live", "Desc", ProductSku.Create("SKU-LIVE").Value, Money.Create(25m).Value);
        var cache = new Mock<ICacheService>();
        cache.Setup(c => c.GetAsync<ProductDto>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProductDto?)null);

        var repository = new Mock<IProductRepository>();
        repository.Setup(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(product);

        var handler = new GetProductQueryHandler(repository.Object, cache.Object, CreateMapper());
        var result = await handler.Handle(new GetProductQuery(product.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Live");
        result.Value.Sku.Should().Be("SKU-LIVE");
    }
}
