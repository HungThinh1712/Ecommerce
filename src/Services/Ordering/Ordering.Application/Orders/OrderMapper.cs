using EventBus.Messages.Events;
using FluentValidation;
using MediatR;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;

namespace Ordering.Application.Orders;

internal static class OrderMapper
{
    public static OrderDto ToDto(Order order) =>
        new(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            order.Currency,
            order.Total,
            order.FailureReason,
            order.CreatedAt,
            order.Lines.Select(line => new OrderLineDto(line.VariantId, line.ReservationId, line.Sku, line.ProductName, line.UnitPrice, line.Currency, line.Quantity, line.LineTotal)).ToArray());
}
