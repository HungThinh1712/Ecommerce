using Identity.Domain.Identity;

namespace Identity.Application.Abstractions;

public interface ITransactionRunner
{
    Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken);
}
