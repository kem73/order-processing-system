namespace OrderProcessing.Application.Common.Interfaces.Services;

public interface IIdempotencyService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;
    Task StoreAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default) where T : class;
}
