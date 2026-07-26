using System.Text.RegularExpressions;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.ValueObjects;

public sealed partial class PhoneNumber : ValueObject
{
    public string Value { get; }

    private PhoneNumber(string value) => Value = value;

    [GeneratedRegex(@"^\+?[1-9]\d{6,14}$")]
    private static partial Regex PhoneRegex();

    public static Result<PhoneNumber> Create(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            return Result.Failure<PhoneNumber>(Error.Validation("Phone.Empty", "Phone number cannot be empty."));

        var normalized = Regex.Replace(phoneNumber.Trim(), @"[\s\-\(\)]", string.Empty);

        if (!PhoneRegex().IsMatch(normalized))
            return Result.Failure<PhoneNumber>(Error.Validation("Phone.Invalid", "Phone number format is invalid."));

        return Result.Success(new PhoneNumber(normalized));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
