using EventBus.Messages.Events;
using Ordering.Domain.Orders;

namespace Ordering.Application.Abstractions;

public interface IOrderRepository
{
    Task InsertAsync(Order order, CancellationToken cancellationToken);
    Task UpdateAsync(Order order, IntegrationEvent? unpublishedEvent, CancellationToken cancellationToken);
    Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<UnpublishedEvent>> ListUnpublishedAsync(CancellationToken cancellationToken);
    Task ClearUnpublishedAsync(Guid orderId, Guid eventId, CancellationToken cancellationToken);
}
