using Moq;
using Ordering.Application.Abstractions;
using Ordering.Application.Orders;
using Ordering.Domain.Orders;

namespace Ordering.UnitTests.Orders;

public class CheckoutTests
{
    private readonly Mock<IOrderRepository> _orders = new();
    private readonly Mock<ICatalogCheckout> _catalog = new();
    private readonly Mock<ICatalogProjection> _projection = new();

    public CheckoutTests()
    {
        _orders.Setup(repository => repository.InsertAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _orders.Setup(repository => repository.UpdateAsync(It.IsAny<Order>(), It.IsAny<EventBus.Messages.Events.IntegrationEvent?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task Place_uses_the_catalog_reservation_price()
    {
        var variantId = Guid.CreateVersion7();
        _projection.Setup(store => store.FindVariantAsync(variantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new KnownVariant(Guid.CreateVersion7(), "Gold Ring", "Active", variantId, "RING-1", true));
        _catalog.Setup(client => client.ReserveAsync(It.IsAny<Guid>(), variantId, 2, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid reservationId, Guid _, int quantity, CancellationToken _) => new ReservedLine(reservationId, variantId, "RING-1", 250m, "usd", quantity));
        Order? saved = null;
        _orders.Setup(repository => repository.UpdateAsync(It.IsAny<Order>(), It.IsAny<EventBus.Messages.Events.IntegrationEvent?>(), It.IsAny<CancellationToken>()))
            .Callback<Order, EventBus.Messages.Events.IntegrationEvent?, CancellationToken>((order, _, _) => saved = order)
            .Returns(Task.CompletedTask);

        var handler = new PlaceOrderCommandHandler(_orders.Object, _catalog.Object, _projection.Object);
        var result = await handler.Handle(new PlaceOrderCommand(Guid.CreateVersion7(), [new OrderLineRequest(variantId, 2)]), CancellationToken.None);

        Assert.Equal(500m, result.Total);
        Assert.Equal("USD", result.Currency);
        Assert.Equal("Gold Ring", result.Lines[0].ProductName);
        Assert.Equal(OrderStatus.Placed, saved!.Status);
    }

    [Fact]
    public async Task Place_releases_earlier_reservations_when_a_later_line_fails()
    {
        var first = Guid.CreateVersion7();
        var second = Guid.CreateVersion7();
        _catalog.Setup(client => client.ReserveAsync(It.IsAny<Guid>(), first, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid reservationId, Guid variantId, int quantity, CancellationToken _) => new ReservedLine(reservationId, variantId, "A", 100m, "USD", quantity));
        _catalog.Setup(client => client.ReserveAsync(It.IsAny<Guid>(), second, 1, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new CatalogRejectedException(409, "Insufficient stock."));
        Guid? released = null;
        _catalog.Setup(client => client.ReleaseAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, CancellationToken>((id, _) => released = id)
            .Returns(Task.CompletedTask);

        var handler = new PlaceOrderCommandHandler(_orders.Object, _catalog.Object, _projection.Object);
        var exception = await Assert.ThrowsAsync<OrderRejectedException>(() => handler.Handle(
            new PlaceOrderCommand(Guid.CreateVersion7(), [new OrderLineRequest(first, 1), new OrderLineRequest(second, 1)]),
            CancellationToken.None));

        Assert.Equal("Insufficient stock.", exception.Message);
        Assert.NotNull(released);
        _orders.Verify(repository => repository.UpdateAsync(It.Is<Order>(order => order.Status == OrderStatus.Failed), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Confirm_does_not_commit_stock_unless_the_order_is_placed()
    {
        var order = Order.Begin(Guid.CreateVersion7(), [(Guid.CreateVersion7(), 1, Guid.CreateVersion7())], DateTime.UtcNow);
        _orders.Setup(repository => repository.GetAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);

        var handler = new ConfirmOrderCommandHandler(_orders.Object, _catalog.Object);
        var exception = await Assert.ThrowsAsync<OrderRuleException>(() => handler.Handle(new ConfirmOrderCommand(order.Id), CancellationToken.None));

        Assert.Equal("order.state", exception.Code);
        _catalog.Verify(client => client.CommitAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Cancel_does_not_release_stock_for_a_confirmed_order()
    {
        var order = Order.Begin(Guid.CreateVersion7(), [(Guid.CreateVersion7(), 1, Guid.CreateVersion7())], DateTime.UtcNow);
        order.CapturePrice(order.Lines.Single().ReservationId, "RING-1", "Gold Ring", 100m, "USD", DateTime.UtcNow);
        order.MarkPlaced(DateTime.UtcNow);
        order.Confirm(DateTime.UtcNow);
        _orders.Setup(repository => repository.GetAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);

        var handler = new CancelOrderCommandHandler(_orders.Object, _catalog.Object);
        var exception = await Assert.ThrowsAsync<OrderRuleException>(() => handler.Handle(new CancelOrderCommand(order.Id, "changed my mind"), CancellationToken.None));

        Assert.Equal("order.cancel", exception.Code);
        _catalog.Verify(client => client.ReleaseAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void Confirmed_order_cannot_be_cancelled()
    {
        var order = Order.Begin(Guid.CreateVersion7(), [(Guid.CreateVersion7(), 1, Guid.CreateVersion7())], DateTime.UtcNow);
        order.CapturePrice(order.Lines.Single().ReservationId, "RING-1", "Gold Ring", 100m, "USD", DateTime.UtcNow);
        order.MarkPlaced(DateTime.UtcNow);
        order.Confirm(DateTime.UtcNow);

        Assert.Throws<OrderRuleException>(() => order.Cancel("changed my mind", DateTime.UtcNow));
    }
}
