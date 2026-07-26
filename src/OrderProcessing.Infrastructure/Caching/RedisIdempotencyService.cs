using OrderProcessing.Application.Common.Interfaces.Services;
using System.Text.Json;

namespace OrderProcessing.Infrastructure.Caching;

public sealed class RedisIdempotencyService(ICacheService cache) : IIdempotencyService
{
    private const string Prefix = "idempotency:";

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class =>
        cache.GetAsync<T>($"{Prefix}{key}", cancellationToken);

    public Task StoreAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default) where T : class =>
        cache.SetAsync($"{Prefix}{key}", value, ttl, cancellationToken);
}
