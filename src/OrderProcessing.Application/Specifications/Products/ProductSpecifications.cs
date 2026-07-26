using System.Linq.Expressions;
using OrderProcessing.Domain.Entities.Products;
using OrderProcessing.Domain.Enums;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Specifications.Products;

public sealed class ActiveProductsSpecification : Specification<Product>
{
    public override Expression<Func<Product, bool>> ToExpression() =>
        p => p.Status == ProductStatus.Active;
}

public sealed class ProductByStatusSpecification : Specification<Product>
{
    private readonly ProductStatus _status;

    public ProductByStatusSpecification(ProductStatus status) => _status = status;

    public override Expression<Func<Product, bool>> ToExpression() =>
        p => p.Status == _status;
}

public sealed class ProductBySkuSpecification : Specification<Product>
{
    private readonly string _sku;

    public ProductBySkuSpecification(string sku) => _sku = sku.ToUpperInvariant();

    public override Expression<Func<Product, bool>> ToExpression() =>
        p => p.Sku.Value == _sku;
}
