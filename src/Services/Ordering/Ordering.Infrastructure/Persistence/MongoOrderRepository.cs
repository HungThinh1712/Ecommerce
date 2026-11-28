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

public sealed class OrderLineDocument
{
    public Guid VariantId { get; set; }
    public Guid ReservationId { get; set; }
    public string Sku { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; } = "";
    public int Quantity { get; set; }
    public bool PriceCaptured { get; set; }
}

public sealed class StoredIntegrationEvent
{
    public Guid EventId { get; set; }
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "";
}

public sealed class MongoOrderRepository : IOrderRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IMongoCollection<OrderDocument> _orders;

    public MongoOrderRepository(IMongoDatabase database) => _orders = database.GetCollection<OrderDocument>("orders");

    public Task InsertAsync(Order order, CancellationToken cancellationToken) =>
        _orders.InsertOneAsync(ToDocument(order, []), cancellationToken: cancellationToken);

    public async Task UpdateAsync(Order order, IntegrationEvent? unpublishedEvent, CancellationToken cancellationToken)
    {
        var existing = await _orders.Find(document => document.Id == order.Id).FirstOrDefaultAsync(cancellationToken);
        var events = existing?.UnpublishedEvents ?? [];
        if (unpublishedEvent is not null)
        {
            events.Add(new StoredIntegrationEvent
            {
                EventId = unpublishedEvent.EventId,
                Type = unpublishedEvent.GetType().Name,
                Payload = JsonSerializer.Serialize(unpublishedEvent, unpublishedEvent.GetType(), JsonOptions)
            });
        }

        await _orders.ReplaceOneAsync(document => document.Id == order.Id, ToDocument(order, events), cancellationToken: cancellationToken);
    }

    public async Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var document = await _orders.Find(item => item.Id == id).FirstOrDefaultAsync(cancellationToken);
        return document is null ? null : ToOrder(document);
    }

    public async Task<IReadOnlyList<UnpublishedEvent>> ListUnpublishedAsync(CancellationToken cancellationToken)
    {
        var documents = await _orders.Find(document => document.UnpublishedEvents.Count > 0).Limit(20).ToListAsync(cancellationToken);
        return documents.SelectMany(document => document.UnpublishedEvents.Select(stored => new UnpublishedEvent(document.Id, Deserialize(stored)))).ToArray();
    }

    public async Task ClearUnpublishedAsync(Guid orderId, Guid eventId, CancellationToken cancellationToken)
    {
        var update = Builders<OrderDocument>.Update.PullFilter(document => document.UnpublishedEvents, stored => stored.EventId == eventId);
        await _orders.UpdateOneAsync(document => document.Id == orderId, update, cancellationToken: cancellationToken);
    }

    private static IntegrationEvent Deserialize(StoredIntegrationEvent stored)
    {
        var type = stored.Type switch
        {
            nameof(OrderPlacedIntegrationEvent) => typeof(OrderPlacedIntegrationEvent),
            nameof(OrderConfirmedIntegrationEvent) => typeof(OrderConfirmedIntegrationEvent),
            nameof(OrderCancelledIntegrationEvent) => typeof(OrderCancelledIntegrationEvent),
            _ => throw new InvalidOperationException($"Unknown order event {stored.Type}.")
        };
        return (IntegrationEvent)JsonSerializer.Deserialize(stored.Payload, type, JsonOptions)!;
    }

    private static OrderDocument ToDocument(Order order, List<StoredIntegrationEvent> events) => new()
    {
        Id = order.Id,
        CustomerId = order.CustomerId,
        Status = order.Status.ToString(),
        Currency = order.Currency,
        Total = order.Total,
        FailureReason = order.FailureReason,
        CreatedAt = order.CreatedAt,
        UpdatedAt = order.UpdatedAt,
        Lines = order.Lines.Select(line => new OrderLineDocument
        {
            VariantId = line.VariantId,
            ReservationId = line.ReservationId,
            Sku = line.Sku,
            ProductName = line.ProductName,
            UnitPrice = line.UnitPrice,
            Currency = line.Currency,
            Quantity = line.Quantity,
            PriceCaptured = line.PriceCaptured
        }).ToList(),
        UnpublishedEvents = events
    };

    private static Order ToOrder(OrderDocument document) =>
        Order.Restore(
            document.Id,
            document.CustomerId,
            Enum.Parse<OrderStatus>(document.Status),
            document.Currency,
            document.Total,
            document.FailureReason,
            document.CreatedAt,
            document.UpdatedAt,
            document.Lines.Select(line => OrderLine.Restore(line.VariantId, line.ReservationId, line.Sku, line.ProductName, line.UnitPrice, line.Currency, line.Quantity, line.PriceCaptured)).ToArray());
}
