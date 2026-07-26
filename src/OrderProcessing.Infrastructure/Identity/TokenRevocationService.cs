using OrderProcessing.Application.Common.Interfaces.Services;

namespace OrderProcessing.Infrastructure.Identity;

public sealed class TokenRevocationService(StackExchange.Redis.IConnectionMultiplexer redis) : ITokenRevocationService
{
    private const string Prefix = "revoked:jti:";

    public async Task RevokeTokenAsync(string jti, DateTime expiresAt, CancellationToken cancellationToken = default)
    {
        var db = redis.GetDatabase();
        var ttl = expiresAt - DateTime.UtcNow;
        if (ttl > TimeSpan.Zero)
            await db.StringSetAsync($"{Prefix}{jti}", "1", ttl);
    }

    public async Task<bool> IsTokenRevokedAsync(string jti, CancellationToken cancellationToken = default)
    {
        var db = redis.GetDatabase();
        return await db.KeyExistsAsync($"{Prefix}{jti}");
    }
}
