using EventBus.Messages.Events;
using FluentValidation;
using MediatR;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;
using Ordering.Domain.Constants;

namespace Ordering.Application.Orders;

public sealed class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, OrderDto>
{
    private readonly IOrderRepository _orders;
    private readonly ICatalogCheckout _catalog;

    public CancelOrderCommandHandler(IOrderRepository orders, ICatalogCheckout catalog)
    {
        _orders = orders;
        _catalog = catalog;
    }

    public async Task<OrderDto> Handle(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await _orders.GetAsync(command.Id, cancellationToken) ?? throw new OrderNotFoundException();
        if (order.Status == OrderStatus.Cancelled)
            return OrderMapper.ToDto(order);
        if (order.Status is not (OrderStatus.Placed or OrderStatus.Pending or OrderStatus.Failed))
            throw new OrderRuleException(OrderingErrors.Cancel, "Only a placed order can be cancelled.");

        foreach (var line in order.Lines)
        {
            try
            {
                await _catalog.ReleaseAsync(line.ReservationId, cancellationToken);
            }
            catch (CatalogRejectedException ex) when (ex.StatusCode == 404)
            {
            }
        }

        order.Cancel(command.Reason ?? "Cancelled by customer.", DateTime.UtcNow);
        await _orders.UpdateAsync(order, OrderEvents.Cancelled(order), cancellationToken);
        return OrderMapper.ToDto(order);
    }
}
