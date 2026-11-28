using EventBus.Messages.Events;
using FluentValidation;
using MediatR;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;
using Ordering.Domain.Constants;

namespace Ordering.Application.Orders;

public sealed class ConfirmOrderCommandHandler : IRequestHandler<ConfirmOrderCommand, OrderDto>
{
    private readonly IOrderRepository _orders;
    private readonly ICatalogCheckout _catalog;
    private readonly IPaymentClient _payments;

    public ConfirmOrderCommandHandler(IOrderRepository orders, ICatalogCheckout catalog, IPaymentClient payments)
    {
        _orders = orders;
        _catalog = catalog;
        _payments = payments;
    }

    public async Task<OrderDto> Handle(ConfirmOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await _orders.GetAsync(command.Id, cancellationToken) ?? throw new OrderNotFoundException();
        if (order.Status == OrderStatus.Confirmed)
            return OrderMapper.ToDto(order);
        if (order.Status != OrderStatus.Placed)
            throw new OrderRuleException(OrderingErrors.State, $"Order is {order.Status} and cannot continue this step.");

        await _payments.ChargeAsync(order.Id, order.Total, order.Currency, cancellationToken);

        foreach (var line in order.Lines)
            await _catalog.CommitAsync(line.ReservationId, cancellationToken);

        order.Confirm(DateTime.UtcNow);
        await _orders.UpdateAsync(order, OrderEvents.Confirmed(order), cancellationToken);
        return OrderMapper.ToDto(order);
    }
}
