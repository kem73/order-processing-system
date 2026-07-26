namespace OrderProcessing.Api.Contracts.Responses;

public sealed record ApiResponse<T>(bool Success, T? Data, string? Message = null, IReadOnlyList<string>? Errors = null)
{
    public static ApiResponse<T> Ok(T data, string? message = null) => new(true, data, message);
    public static ApiResponse<T> Fail(string message, IReadOnlyList<string>? errors = null) => new(false, default, message, errors);
}
