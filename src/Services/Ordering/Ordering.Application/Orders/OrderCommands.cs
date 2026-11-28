using EventBus.Messages.Events;
using FluentValidation;
using MediatR;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;

namespace Ordering.Application.Orders;

public interface ICommand<out TResponse> : IRequest<TResponse>;

public interface IQuery<out TResponse> : IRequest<TResponse>;

public sealed record OrderLineRequest(Guid VariantId, int Quantity);

public sealed record OrderLineDto(Guid VariantId, Guid ReservationId, string Sku, string ProductName, decimal UnitPrice, string Currency, int Quantity, decimal LineTotal);

public sealed record OrderDto(Guid Id, Guid CustomerId, string Status, string Currency, decimal Total, string? FailureReason, DateTime CreatedAt, IReadOnlyList<OrderLineDto> Lines);

public sealed record PlaceOrderCommand(Guid CustomerId, IReadOnlyList<OrderLineRequest> Lines) : ICommand<OrderDto>;

public sealed class PlaceOrderCommandValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderCommandValidator()
    {
        RuleFor(command => command.CustomerId).NotEmpty();
        RuleFor(command => command.Lines).NotEmpty().Must(lines => lines.Count <= 20);
        RuleForEach(command => command.Lines).ChildRules(line =>
        {
            line.RuleFor(item => item.VariantId).NotEmpty();
            line.RuleFor(item => item.Quantity).InclusiveBetween(1, 100);
        });
        RuleFor(command => command.Lines).Must(lines => lines.Select(line => line.VariantId).Distinct().Count() == lines.Count)
            .WithMessage("Each variant can appear only once on an order.");
    }
}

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

public sealed record GetOrderQuery(Guid Id) : IQuery<OrderDto?>;

public sealed class GetOrderQueryHandler : IRequestHandler<GetOrderQuery, OrderDto?>
{
    private readonly IOrderRepository _orders;

    public GetOrderQueryHandler(IOrderRepository orders) => _orders = orders;

    public async Task<OrderDto?> Handle(GetOrderQuery query, CancellationToken cancellationToken)
    {
        var order = await _orders.GetAsync(query.Id, cancellationToken);
        return order is null ? null : OrderMapper.ToDto(order);
    }
}

public sealed record CancelOrderCommand(Guid Id, string? Reason) : ICommand<OrderDto>;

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
            throw new OrderRuleException("order.cancel", "Only a placed order can be cancelled.");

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

public sealed record ConfirmOrderCommand(Guid Id) : ICommand<OrderDto>;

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
            throw new OrderRuleException("order.state", $"Order is {order.Status} and cannot continue this step.");

        await _payments.ChargeAsync(order.Id, order.Total, order.Currency, cancellationToken);

        foreach (var line in order.Lines)
            await _catalog.CommitAsync(line.ReservationId, cancellationToken);

        order.Confirm(DateTime.UtcNow);
        await _orders.UpdateAsync(order, OrderEvents.Confirmed(order), cancellationToken);
        return OrderMapper.ToDto(order);
    }
}

public sealed class OrderNotFoundException : Exception
{
    public OrderNotFoundException() : base("Order was not found.")
    {
    }
}

public sealed class OrderRejectedException : Exception
{
    public OrderRejectedException(string message) : base(message)
    {
    }
}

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
