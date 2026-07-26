using OrderProcessing.Domain.Exceptions;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Common.Extensions;

public static class DomainResultExtensions
{
    public static Result Execute(Action action)
    {
        try
        {
            action();
            return Result.Success();
        }
        catch (BusinessRuleViolationException ex)
        {
            return Result.Failure(Error.Validation(ex.Code, ex.Message));
        }
    }

    public static Result<T> Execute<T>(Func<T> func)
    {
        try
        {
            return Result.Success(func());
        }
        catch (BusinessRuleViolationException ex)
        {
            return Result.Failure<T>(Error.Validation(ex.Code, ex.Message));
        }
    }

    public static async Task<Result> ExecuteAsync(Func<Task> action)
    {
        try
        {
            await action();
            return Result.Success();
        }
        catch (BusinessRuleViolationException ex)
        {
            return Result.Failure(Error.Validation(ex.Code, ex.Message));
        }
    }
}
