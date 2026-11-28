using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
        return order is null || !CurrentCustomer.CanRead(User, order.CustomerId) ? NotFound() : Ok(order);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancelBody? body, CancellationToken cancellationToken)
    {
        var existing = await _mediator.Send(new GetOrderQuery(id), cancellationToken);
        if (existing is null || !CurrentCustomer.CanRead(User, existing.CustomerId))
            return NotFound();

        return Ok(await _mediator.Send(new CancelOrderCommand(id, body?.Reason), cancellationToken));
    }

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Roles = "Admin,InventoryManager")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(new ConfirmOrderCommand(id), cancellationToken));
}

public sealed record PlaceOrderBody(IReadOnlyList<OrderLineRequest> Lines);

public sealed record CancelBody(string? Reason);

public static class CurrentCustomer
{
    public static Guid Require(ClaimsPrincipal user)
    {
        var value = user.FindFirst("sub")?.Value;
        if (!Guid.TryParse(value, out var customerId) || customerId == Guid.Empty)
            throw new UnauthorizedAccessException("A customer identity is required.");
        return customerId;
    }

    public static bool CanRead(ClaimsPrincipal user, Guid customerId) =>
        user.IsInRole("Admin") || user.IsInRole("InventoryManager") || user.IsInRole("ProductManager") || Require(user) == customerId;
}

public sealed class ProblemMiddleware
{
    private readonly RequestDelegate _next;

    public ProblemMiddleware(RequestDelegate next) => _next = next;

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var (status, title) = ex switch
            {
                ValidationException => (400, "One or more validation errors occurred."),
                UnauthorizedAccessException => (401, ex.Message),
                OrderNotFoundException => (404, ex.Message),
                OrderRejectedException => (409, ex.Message),
                Ordering.Domain.Orders.OrderRuleException => (422, ex.Message),
                Ordering.Application.Abstractions.CatalogRejectedException rejected => (rejected.StatusCode is 404 or 409 ? rejected.StatusCode : 502, rejected.Message),
                _ => (500, "An unexpected error occurred.")
            };
            if (status >= 500 && ex is not Ordering.Application.Abstractions.CatalogRejectedException)
                context.RequestServices.GetRequiredService<ILogger<ProblemMiddleware>>().LogError(ex, "Unhandled order request");

            context.Response.StatusCode = status;
            await Results.Problem(title: title, statusCode: status, detail: status >= 500 && ex is not Ordering.Application.Abstractions.CatalogRejectedException ? "An unexpected error occurred." : title).ExecuteAsync(context);
        }
    }
}
