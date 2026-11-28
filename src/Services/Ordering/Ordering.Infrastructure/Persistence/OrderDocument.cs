using System.Text.Json;
using EventBus.Messages.Events;
using MongoDB.Driver;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;

namespace Ordering.Infrastructure.Persistence;

public sealed class OrderDocument
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string Status { get; set; } = "";
    public string Currency { get; set; } = "";
    public decimal Total { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<OrderLineDocument> Lines { get; set; } = [];
    public List<StoredIntegrationEvent> UnpublishedEvents { get; set; } = [];
}
