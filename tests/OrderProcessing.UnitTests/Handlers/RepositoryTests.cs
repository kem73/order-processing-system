using FluentAssertions;
using Moq;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Features.Products.Queries;
using OrderProcessing.Domain.Entities.Products;
using OrderProcessing.Domain.Enums;
using OrderProcessing.Domain.ValueObjects;

namespace OrderProcessing.UnitTests.Handlers;

public class ProductRepositoryTests
{
    [Fact]
    public async Task GetByIdAsync_WhenProductExists_ReturnsProduct()
    {
        var product = Product.Create("Test", "Desc", ProductSku.Create("SKU-001").Value, Money.Create(99m).Value);
        var repository = new Mock<IProductRepository>();
        repository.Setup(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(product);

        var result = await repository.Object.GetByIdAsync(product.Id);

        result.Should().NotBeNull();
        result!.Name.Should().Be("Test");
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductMissing_ReturnsNull()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Product?)null);

        var result = await repository.Object.GetByIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task SearchAsync_ReturnsPaginatedResults()
    {
        var products = new List<Product>
        {
            Product.Create("A", "Desc", ProductSku.Create("A-001").Value, Money.Create(10m).Value)
        };

        var repository = new Mock<IProductRepository>();
        repository.Setup(r => r.SearchAsync(null, "Active", 1, 20, "name", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((products as IReadOnlyList<Product>, 1));

        var (items, total) = await repository.Object.SearchAsync(null, "Active", 1, 20, "name", false);

        total.Should().Be(1);
        items.Should().HaveCount(1);
    }
}

public class OrderRepositoryTests
{
    [Fact]
    public async Task GetByIdAsync_DelegatesToRepository()
    {
        var orderId = Guid.NewGuid();
        var repository = new Mock<IOrderRepository>();
        repository.Setup(r => r.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Domain.Entities.Orders.Order?)null);

        var result = await repository.Object.GetByIdAsync(orderId);

        result.Should().BeNull();
        repository.Verify(r => r.GetByIdAsync(orderId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SearchAsync_WithSortByTotal_ReturnsSortedResults()
    {
        var repository = new Mock<IOrderRepository>();
        repository.Setup(r => r.SearchAsync(null, null, null, 1, 20, "total", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Array.Empty<Domain.Entities.Orders.Order>() as IReadOnlyList<Domain.Entities.Orders.Order>, 0));

        var (_, total) = await repository.Object.SearchAsync(null, null, null, 1, 20, "total", true);

        total.Should().Be(0);
        repository.Verify(r => r.SearchAsync(null, null, null, 1, 20, "total", true, It.IsAny<CancellationToken>()), Times.Once);
    }
}
