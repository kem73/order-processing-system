using System.Text.RegularExpressions;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.ValueObjects;

public sealed partial class ProductSku : ValueObject
{
    public string Value { get; }

    private ProductSku(string value) => Value = value;

    [GeneratedRegex(@"^[A-Z0-9\-]{3,50}$")]
    private static partial Regex SkuRegex();

    public static Result<ProductSku> Create(string sku)
    {
        if (string.IsNullOrWhiteSpace(sku))
            return Result.Failure<ProductSku>(Error.Validation("Sku.Empty", "SKU cannot be empty."));

        var normalized = sku.Trim().ToUpperInvariant();

        if (!SkuRegex().IsMatch(normalized))
            return Result.Failure<ProductSku>(Error.Validation("Sku.Invalid", "SKU must be 3-50 alphanumeric characters."));

        return Result.Success(new ProductSku(normalized));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
