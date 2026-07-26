namespace OrderProcessing.Api.Contracts.Requests.Auth;

public sealed record RegisterRequest(string Email, string Password, string FirstName, string LastName);
public sealed record CreateUserRequest(string Email, string Password, string FirstName, string LastName, string Role);
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshTokenRequest(string RefreshToken);
public sealed record LogoutRequest(string RefreshToken);
