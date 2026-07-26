using OrderProcessing.Application.Common.Exceptions;

namespace OrderProcessing.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        ExceptionProblemDetailsMapper.TryMap(exception, out var statusCode, out var title, out var code);

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = ExceptionProblemDetailsMapper.GetDetail(exception),
            Instance = context.Request.Path,
            Type = $"https://httpstatuses.com/{statusCode}"
        };

        if (code is not null)
            problem.Extensions["code"] = code;

        problem.Extensions["correlationId"] = context.Items["CorrelationId"]?.ToString();

        await context.Response.WriteAsJsonAsync(problem);
    }
}
