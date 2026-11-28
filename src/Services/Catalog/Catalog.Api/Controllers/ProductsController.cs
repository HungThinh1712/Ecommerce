using Catalog.Application.Abstractions;
using Catalog.Application.Catalog;
using Catalog.Application.Catalog.Attributes;
using Catalog.Application.Catalog.Inventory;
using Catalog.Application.Catalog.Products;
using Catalog.Application.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/v1/products")]
public sealed class ProductsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUser _currentUser;

    public ProductsController(IMediator mediator, ICurrentUser currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    [Authorize(Policy = Permissions.ProductCreate)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateProductCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        SetETag(result.Version);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] Guid? categoryId = null, [FromQuery] ProductStatus? status = null, CancellationToken cancellationToken = default)
    {
        var publishedOnly = !_currentUser.CanViewUnpublished;
        var result = await _mediator.Send(new GetProductsQuery(page, pageSize, search, categoryId, status, publishedOnly, _currentUser.HasPermission(Permissions.InventoryRead)), cancellationToken);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var product = await _mediator.Send(new GetProductByIdQuery(id, !_currentUser.CanViewUnpublished, _currentUser.HasPermission(Permissions.InventoryRead)), cancellationToken);
        if (product is null)
            return NotFound();

        SetETag(product.Version);
        return Ok(product);
    }

    [Authorize(Policy = Permissions.ProductUpdate)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateProductBody body, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateProductCommand(id, RequireVersion(), body.Name, body.Slug, body.Description, body.MetadataJson, body.CategoryId, body.Attributes), cancellationToken);
        SetETag(result.Version);
        return Ok(result);
    }

    [Authorize(Policy = Permissions.ProductUpdate)]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, ChangeStatusBody body, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new ChangeProductStatusCommand(id, RequireVersion(), body.Status), cancellationToken);
        SetETag(result.Version);
        return Ok(result);
    }

    [Authorize(Policy = Permissions.ProductDelete)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteProductCommand(id, RequireVersion()), cancellationToken);
        return NoContent();
    }

    [Authorize(Policy = Permissions.ProductUpdate)]
    [HttpPost("{id:guid}/variants")]
    public async Task<IActionResult> AddVariant(Guid id, VariantBody body, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new AddProductVariantCommand(id, RequireVersion(), body.Sku, body.Name, body.Price, body.Currency, body.Quantity), cancellationToken);
        SetETag(result.Version);
        return Ok(result);
    }

    [Authorize(Policy = Permissions.ProductUpdate)]
    [HttpPut("{id:guid}/variants/{variantId:guid}")]
    public async Task<IActionResult> UpdateVariant(Guid id, Guid variantId, UpdateVariantBody body, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateProductVariantCommand(id, variantId, RequireVersion(), body.Name, body.Price, body.Currency, body.IsActive), cancellationToken);
        SetETag(result.Version);
        return Ok(result);
    }

    [Authorize(Policy = Permissions.ProductUpdate)]
    [HttpDelete("{id:guid}/variants/{variantId:guid}")]
    public async Task<IActionResult> DeleteVariant(Guid id, Guid variantId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new DeleteProductVariantCommand(id, variantId, RequireVersion()), cancellationToken);
        SetETag(result.Version);
        return Ok(result);
    }

    [Authorize(Policy = Permissions.ProductUpdate)]
    [HttpPost("{id:guid}/images")]
    public async Task<IActionResult> AddImage(Guid id, ImageBody body, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new AddProductImageCommand(id, RequireVersion(), body.Url, body.AltText, body.SortOrder, body.IsPrimary), cancellationToken);
        SetETag(result.Version);
        return Ok(result);
    }

    [Authorize(Policy = Permissions.ProductUpdate)]
    [HttpDelete("{id:guid}/images/{imageId:guid}")]
    public async Task<IActionResult> DeleteImage(Guid id, Guid imageId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new DeleteProductImageCommand(id, imageId, RequireVersion()), cancellationToken);
        SetETag(result.Version);
        return Ok(result);
    }

    private long RequireVersion()
    {
        if (!ETags.TryParse(Request.Headers.IfMatch.ToString(), out var version))
            throw AppException.PreconditionRequired("If-Match header with the product version is required.");

        return version;
    }

    private void SetETag(long version) => Response.Headers.ETag = ETags.Format(version);
}

public sealed record UpdateProductBody(string Name, string? Slug, string? Description, string? MetadataJson, Guid CategoryId, IReadOnlyList<AttributeInput>? Attributes);
public sealed record ChangeStatusBody(ProductStatus Status);
public sealed record VariantBody(string Sku, string Name, decimal Price, string Currency, int Quantity);
public sealed record UpdateVariantBody(string Name, decimal Price, string Currency, bool IsActive);
public sealed record ImageBody(string Url, string? AltText, int SortOrder, bool IsPrimary);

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

public sealed record AttributeBody(string Name, string Code, AttributeDataType DataType, bool IsRequired, int SortOrder);
public sealed record UpdateAttributeBody(string Name, bool IsRequired, int SortOrder);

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
