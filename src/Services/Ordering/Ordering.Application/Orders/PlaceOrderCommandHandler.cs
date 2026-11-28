using EventBus.Messages.Events;
using FluentValidation;
using MediatR;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;

namespace Ordering.Application.Orders;

public sealed class PlaceOrderCommandHandler : IRequestHandler<PlaceOrderCommand, OrderDto>
{
    private readonly IOrderRepository _orders;
    private readonly ICatalogCheckout _catalog;
    private readonly ICatalogProjection _projection;

    public PlaceOrderCommandHandler(IOrderRepository orders, ICatalogCheckout catalog, ICatalogProjection projection)
    {
        _orders = orders;
        _catalog = catalog;
        _projection = projection;
    }

    public async Task<OrderDto> Handle(PlaceOrderCommand command, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var requested = command.Lines.Select(line => (line.VariantId, line.Quantity, ReservationId: Guid.CreateVersion7())).ToArray();
        var order = Order.Begin(command.CustomerId, requested, now);
        await _orders.InsertAsync(order, cancellationToken);
        var reserved = new List<Guid>();

        try
        {
            foreach (var line in order.Lines)
            {
                var known = await _projection.FindVariantAsync(line.VariantId, cancellationToken);
                if (known is not null && (known.Status != "Active" || !known.IsActive))
                    throw new CatalogRejectedException(409, "Variant is not available for sale.");

                var held = await _catalog.ReserveAsync(line.ReservationId, line.VariantId, line.Quantity, cancellationToken);
                reserved.Add(held.ReservationId);
                order.CapturePrice(held.ReservationId, held.Sku, known?.ProductName ?? held.Sku, held.UnitPrice, held.Currency, now);
            }

            order.MarkPlaced(now);
            await _orders.UpdateAsync(order, OrderEvents.Placed(order), cancellationToken);
            return OrderMapper.ToDto(order);
        }
        catch (Exception ex) when (ex is CatalogRejectedException or OrderRuleException)
        {
            await ReleaseAsync(reserved, cancellationToken);
            order.MarkFailed(ex.Message, DateTime.UtcNow);
            await _orders.UpdateAsync(order, null, cancellationToken);
            throw new OrderRejectedException(ex.Message);
        }
    }

    private async Task ReleaseAsync(IReadOnlyList<Guid> reservationIds, CancellationToken cancellationToken)
    {
        foreach (var reservationId in reservationIds)
        {
            try
            {
                await _catalog.ReleaseAsync(reservationId, cancellationToken);
            }
            catch (CatalogRejectedException)
            {
            }
        }
    }
}
