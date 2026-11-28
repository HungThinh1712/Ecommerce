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
            throw AppException.NotFound("Product was not found.");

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
