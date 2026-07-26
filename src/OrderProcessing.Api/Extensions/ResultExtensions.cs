using Microsoft.AspNetCore.Mvc;
using OrderProcessing.Api.Contracts.Responses;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Api.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this Result<T> result, ControllerBase controller) =>
        result.IsSuccess
            ? controller.Ok(ApiResponse<T>.Ok(result.Value))
            : controller.ProblemResult(result.Error);

    public static IActionResult ToActionResult(this Result result, ControllerBase controller) =>
        result.IsSuccess
            ? controller.Ok(ApiResponse<object>.Ok(new { }))
            : controller.ProblemResult(result.Error);

    public static IActionResult ToCreatedResult<T>(
        this Result<T> result, ControllerBase controller, string actionName, object routeValues) =>
        result.IsSuccess
            ? controller.CreatedAtAction(actionName, routeValues, ApiResponse<T>.Ok(result.Value))
            : controller.ProblemResult(result.Error);

    public static IActionResult ProblemResult(this ControllerBase controller, Error error)
    {
        var statusCode = error.Code switch
        {
            var c when c.Contains("NotFound", StringComparison.Ordinal) => StatusCodes.Status404NotFound,
            var c when c.Contains("Conflict", StringComparison.Ordinal) || c.Contains("Exists", StringComparison.Ordinal) =>
                StatusCodes.Status409Conflict,
            "Auth.Unauthorized" => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status422UnprocessableEntity
        };

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = error.Code,
            Detail = error.Message,
            Instance = controller.HttpContext.Request.Path
        };
        problem.Extensions["code"] = error.Code;
        problem.Extensions["correlationId"] = controller.HttpContext.Items["CorrelationId"]?.ToString();

        return controller.StatusCode(statusCode, problem);
    }
}
