using Catalog.Api.Contracts;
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
[Route("api/v1")]
public sealed class AttributesController : ControllerBase
{
    private readonly IMediator _mediator;

    public AttributesController(IMediator mediator) => _mediator = mediator;

    [Authorize(Policy = Permissions.CategoryManage)]
    [HttpPost("categories/{id:guid}/attributes")]
    public async Task<IActionResult> Create(Guid id, AttributeBody body, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new CreateAttributeCommand(id, body.Name, body.Code, body.DataType, body.IsRequired, body.SortOrder), cancellationToken);
        return Created($"/api/v1/attributes/{result.Id}", result);
    }

    [Authorize(Policy = Permissions.ProductRead)]
    [HttpGet("categories/{id:guid}/attributes")]
    public async Task<IActionResult> List(Guid id, CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(new GetAttributesByCategoryQuery(id), cancellationToken));

    [Authorize(Policy = Permissions.CategoryManage)]
    [HttpPut("attributes/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateAttributeBody body, CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(new UpdateAttributeCommand(id, body.Name, body.IsRequired, body.SortOrder), cancellationToken));

    [Authorize(Policy = Permissions.CategoryManage)]
    [HttpDelete("attributes/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteAttributeCommand(id), cancellationToken);
        return NoContent();
    }
}
