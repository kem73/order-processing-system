using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.ValueObjects;

public sealed class Percentage : ValueObject
{
    public decimal Value { get; }

    private Percentage(decimal value) => Value = value;

    public static Result<Percentage> Create(decimal value)
    {
        if (value < 0 || value > 100)
            return Result.Failure<Percentage>(Error.Validation("Percentage.Invalid", "Percentage must be between 0 and 100."));

        return Result.Success(new Percentage(Math.Round(value, 2)));
    }

    public Money ApplyTo(Money amount) =>
        Money.Create(amount.Amount * Value / 100m, amount.Currency).Value;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => $"{Value}%";
}
