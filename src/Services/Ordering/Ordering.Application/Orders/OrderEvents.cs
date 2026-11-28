using EventBus.Messages.Events;
using FluentValidation;
using MediatR;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;

namespace Ordering.Application.Orders;

internal static class OrderEvents
{
    public static OrderPlacedIntegrationEvent Placed(Order order) => new()
    {
        EventId = Guid.CreateVersion7(),
        OccurredAt = order.UpdatedAt ?? order.CreatedAt,
        AggregateId = order.Id,
        AggregateVersion = 1,
        CustomerId = order.CustomerId,
        Total = order.Total,
        Currency = order.Currency,
        Lines = order.Lines.Select(line => new OrderLineContract(line.VariantId, line.ReservationId, line.Sku, line.ProductName, line.UnitPrice, line.Currency, line.Quantity)).ToArray()
    };

    public static OrderConfirmedIntegrationEvent Confirmed(Order order) => new()
    {
        EventId = Guid.CreateVersion7(),
        OccurredAt = order.UpdatedAt ?? DateTime.UtcNow,
        AggregateId = order.Id,
        AggregateVersion = 2,
        CustomerId = order.CustomerId,
        Total = order.Total,
        Currency = order.Currency
    };

    public static OrderCancelledIntegrationEvent Cancelled(Order order) => new()
    {
        EventId = Guid.CreateVersion7(),
        OccurredAt = order.UpdatedAt ?? DateTime.UtcNow,
        AggregateId = order.Id,
        AggregateVersion = 2,
        CustomerId = order.CustomerId,
        Reason = order.FailureReason ?? "Cancelled."
    };
}
