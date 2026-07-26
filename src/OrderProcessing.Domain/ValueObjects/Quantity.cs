using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.ValueObjects;

public sealed class Quantity : ValueObject, IComparable<Quantity>
{
    public int Value { get; }

    private Quantity(int value) => Value = value;

    public static Result<Quantity> Create(int value)
    {
        if (value <= 0)
            return Result.Failure<Quantity>(Error.Validation("Quantity.Invalid", "Quantity must be greater than zero."));

        return Result.Success(new Quantity(value));
    }

    public Quantity Add(Quantity other) => new(Value + other.Value);

    public Quantity Subtract(Quantity other)
    {
        if (Value < other.Value)
            throw new InvalidOperationException("Cannot subtract to negative quantity.");

        return new Quantity(Value - other.Value);
    }

    public int CompareTo(Quantity? other) => other is null ? 1 : Value.CompareTo(other.Value);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}
