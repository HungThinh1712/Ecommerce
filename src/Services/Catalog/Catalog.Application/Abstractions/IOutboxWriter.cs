using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using EventBus.Messages.Events;

namespace Catalog.Application.Abstractions;

public interface IOutboxWriter
{
    void Enqueue<TEvent>(TEvent integrationEvent) where TEvent : IntegrationEvent;
}
