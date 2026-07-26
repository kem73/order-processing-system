using OrderProcessing.Domain.Enums;
using OrderProcessing.Domain.Exceptions;
using OrderProcessing.Domain.ValueObjects;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.Entities.Products;

public sealed class Product : AggregateRoot, IAuditableEntity
{
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public ProductSku Sku { get; private set; } = null!;
    public Money Price { get; private set; } = null!;
    public ProductStatus Status { get; private set; } = ProductStatus.Active;
    public DateTime CreatedAt { get; private set; }
    public string? CreatedBy { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public string? UpdatedBy { get; private set; }

    private readonly List<ProductImage> _images = [];
    public IReadOnlyCollection<ProductImage> Images => _images.AsReadOnly();

    private Product() { }

    public static Product Create(string name, string description, ProductSku sku, Money price)
    {
        if (price.Amount < 0)
            throw new BusinessRuleViolationException("Product.Price", "Product price cannot be negative.");

        return new Product
        {
            Name = name.Trim(),
            Description = description.Trim(),
            Sku = sku,
            Price = price,
            Status = ProductStatus.Active,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Update(string name, string description, Money price)
    {
        if (Status == ProductStatus.Archived)
            throw new BusinessRuleViolationException("Product.Archived", "Archived products cannot be updated.");

        if (price.Amount < 0)
            throw new BusinessRuleViolationException("Product.Price", "Product price cannot be negative.");

        Name = name.Trim();
        Description = description.Trim();
        Price = price;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Archive()
    {
        Status = ProductStatus.Archived;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddImage(string url, int displayOrder)
    {
        _images.Add(ProductImage.Create(Id, url, displayOrder));
    }

    public bool CanBeOrdered() => Status == ProductStatus.Active;
}

public sealed class ProductImage : Entity
{
    public Guid ProductId { get; private set; }
    public string Url { get; private set; } = string.Empty;
    public int DisplayOrder { get; private set; }

    private ProductImage() { }

    public static ProductImage Create(Guid productId, string url, int displayOrder) =>
        new()
        {
            ProductId = productId,
            Url = url,
            DisplayOrder = displayOrder
        };
}
