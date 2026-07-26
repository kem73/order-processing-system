using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.ValueObjects;

public sealed class OrderNumber : ValueObject
{
    public string Value { get; }

    private OrderNumber(string value) => Value = value;

    public static OrderNumber Generate() =>
        new($"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}");

    public static Result<OrderNumber> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<OrderNumber>(Error.Validation("OrderNumber.Empty", "Order number cannot be empty."));

        return Result.Success(new OrderNumber(value.Trim().ToUpperInvariant()));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
