namespace OrderProcessing.Application.Common.Interfaces.Services;

public interface IJwtTokenService
{
    string GenerateAccessToken(Guid userId, string email, IEnumerable<string> roles, IEnumerable<string>? permissions = null);
    string GenerateRefreshToken();
    (Guid UserId, string Email, IEnumerable<string> Roles)? ValidateAccessToken(string token);
}
