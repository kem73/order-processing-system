namespace OrderProcessing.Domain.Exceptions;

public sealed class BusinessRuleViolationException : DomainException
{
    public string Code { get; }

    public BusinessRuleViolationException(string code, string message) : base(message)
    {
        Code = code;
    }
}
