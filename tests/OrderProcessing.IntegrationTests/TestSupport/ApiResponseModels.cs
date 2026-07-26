namespace OrderProcessing.IntegrationTests.TestSupport;

public sealed record ApiWrapper<T>(bool Success, T? Data, string? Message = null);

public sealed record LoginResult(string AccessToken, string RefreshToken, DateTime ExpiresAt);

public sealed record CurrentUserResult(
    Guid UserId, string Email, string FirstName, string LastName,
    string Role, IReadOnlyList<string> Permissions);
