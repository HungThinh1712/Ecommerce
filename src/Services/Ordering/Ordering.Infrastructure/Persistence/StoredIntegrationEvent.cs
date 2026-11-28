using System.Text.Json;
using EventBus.Messages.Events;
using MongoDB.Driver;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;

namespace Ordering.Infrastructure.Persistence;

public sealed class StoredIntegrationEvent
{
    public Guid EventId { get; set; }
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "";
}
