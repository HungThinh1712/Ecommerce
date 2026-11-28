using System.Text.Json;
using EventBus.Messages.Events;
using MongoDB.Driver;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;

namespace Ordering.Infrastructure.Persistence;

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
