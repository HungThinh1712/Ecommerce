namespace Catalog.Application.Abstractions;

public interface ICacheInvalidator
{
    Task FlushAsync(CacheInvalidationBuffer buffer, CancellationToken cancellationToken);
}
