namespace OrderProcessing.Application.Common.Interfaces.Services;

public interface ITokenRevocationService
{
    Task RevokeTokenAsync(string jti, DateTime expiresAt, CancellationToken cancellationToken = default);
    Task<bool> IsTokenRevokedAsync(string jti, CancellationToken cancellationToken = default);
}
