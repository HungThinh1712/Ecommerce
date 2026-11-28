using EventBus.Messages.Events;
using Ordering.Domain.Orders;

namespace Ordering.Application.Abstractions;

public interface IInbox
{
    Task<bool> ExistsAsync(Guid eventId, CancellationToken cancellationToken);
    Task<bool> TryRecordAsync(Guid eventId, CancellationToken cancellationToken);
}
