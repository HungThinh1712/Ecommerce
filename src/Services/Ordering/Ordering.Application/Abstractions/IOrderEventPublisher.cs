using EventBus.Messages.Events;
using Ordering.Domain.Orders;

namespace Ordering.Application.Abstractions;

public interface IOrderEventPublisher
{
    Task PublishAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken);
}
