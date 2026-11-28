using EventBus.Messages.Events;
using Ordering.Domain.Orders;

namespace Ordering.Application.Abstractions;

public interface ICatalogCheckout
{
    Task<ReservedLine> ReserveAsync(Guid reservationId, Guid variantId, int quantity, CancellationToken cancellationToken);
    Task ReleaseAsync(Guid reservationId, CancellationToken cancellationToken);
    Task CommitAsync(Guid reservationId, CancellationToken cancellationToken);
}
