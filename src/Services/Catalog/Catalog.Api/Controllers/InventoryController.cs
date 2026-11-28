using Catalog.Application.Abstractions;
using Catalog.Application.Catalog;
using Catalog.Application.Catalog.Attributes;
using Catalog.Application.Catalog.Inventory;
using Catalog.Application.Catalog.Products;
using Catalog.Application.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/v1/inventory/reservations")]
public sealed class InventoryController : ControllerBase
{
    private readonly IMediator _mediator;

    public InventoryController(IMediator mediator) => _mediator = mediator;

    [Authorize(Policy = Permissions.InventoryUpdate)]
    [HttpPost]
    public async Task<IActionResult> Reserve(ReserveStockCommand command, CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(command, cancellationToken));

    [Authorize(Policy = Permissions.InventoryUpdate)]
    [HttpPost("{id:guid}/release")]
    public async Task<IActionResult> Release(Guid id, CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(new ReleaseStockCommand(id), cancellationToken));

    [Authorize(Policy = Permissions.InventoryUpdate)]
    [HttpPost("{id:guid}/commit")]
    public async Task<IActionResult> Commit(Guid id, CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(new CommitStockCommand(id), cancellationToken));
}
