using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ordering.Api.Contracts;
using Ordering.Api.Security;
using Ordering.Application.Orders;

namespace Ordering.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly MediatR.IMediator _mediator;

    public OrdersController(MediatR.IMediator mediator) => _mediator = mediator;

    [HttpPost]
    public async Task<IActionResult> Place(PlaceOrderBody body, CancellationToken cancellationToken)
    {
        var order = await _mediator.Send(new PlaceOrderCommand(CurrentCustomer.Require(User), body.Lines), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var order = await _mediator.Send(new GetOrderQuery(id), cancellationToken);
        if (order is null || !CurrentCustomer.CanRead(User, order.CustomerId))
            throw new OrderNotFoundException();

        return Ok(order);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancelBody? body, CancellationToken cancellationToken)
    {
        var existing = await _mediator.Send(new GetOrderQuery(id), cancellationToken);
        if (existing is null || !CurrentCustomer.CanRead(User, existing.CustomerId))
            throw new OrderNotFoundException();

        return Ok(await _mediator.Send(new CancelOrderCommand(id, body?.Reason), cancellationToken));
    }

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(new ConfirmOrderCommand(id), cancellationToken));
}
