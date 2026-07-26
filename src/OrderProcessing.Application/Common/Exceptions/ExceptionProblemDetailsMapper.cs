using OrderProcessing.Domain.Exceptions;

namespace OrderProcessing.Application.Common.Exceptions;

public static class ExceptionProblemDetailsMapper
{
    public const int UnprocessableEntity = 422;
    public const int NotFound = 404;
    public const int Conflict = 409;
    public const int Unauthorized = 401;
    public const int BadRequest = 400;
    public const int InternalServerError = 500;

    public static bool TryMap(Exception exception, out int statusCode, out string title, out string? code)
    {
        switch (exception)
        {
            case BusinessRuleViolationException br:
                statusCode = UnprocessableEntity;
                title = "Business Rule Violation";
                code = br.Code;
                return true;
            case EntityNotFoundException:
                statusCode = NotFound;
                title = "Not Found";
                code = null;
                return true;
            case ConcurrencyException:
                statusCode = Conflict;
                title = "Concurrency Conflict";
                code = "Concurrency.Conflict";
                return true;
            case UnauthorizedAccessException:
                statusCode = Unauthorized;
                title = "Unauthorized";
                code = "Auth.Unauthorized";
                return true;
            case FluentValidation.ValidationException:
                statusCode = BadRequest;
                title = "Validation Error";
                code = "Validation.Failed";
                return true;
            default:
                statusCode = InternalServerError;
                title = "Internal Server Error";
                code = null;
                return false;
        }
    }

    public static string GetDetail(Exception exception) => exception switch
    {
        FluentValidation.ValidationException ve => string.Join("; ", ve.Errors.Select(e => e.ErrorMessage)),
        _ => exception.Message
    };
}
