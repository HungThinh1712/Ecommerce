namespace Catalog.Application.Abstractions;

public interface ICacheService
{
    Task<T?> GetOrCreateAsync<T>(string key, TimeSpan ttl, Func<CancellationToken, Task<T?>> factory, CancellationToken cancellationToken) where T : class;
    Task RemoveAsync(string key, CancellationToken cancellationToken);
    Task<long> IncrementAsync(string key, CancellationToken cancellationToken);
    Task<long> GetNumberAsync(string key, CancellationToken cancellationToken);
}
