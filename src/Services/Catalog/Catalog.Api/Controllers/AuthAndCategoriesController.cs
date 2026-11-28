using Catalog.Application.Catalog;
using Catalog.Application.Catalog.Categories;
using Catalog.Application.Common;
using Catalog.Application.Identity;
using Catalog.Domain.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator) => _mediator = mediator;

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<TokenPairResponse>> Register(RegisterCommand command, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await _mediator.Send(command, cancellationToken));

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<TokenPairResponse>> Login(LoginCommand command, CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(command, cancellationToken));

    [AllowAnonymous]
    [HttpPost("refresh-token")]
    public async Task<ActionResult<TokenPairResponse>> Refresh(RefreshTokenCommand command, CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(command, cancellationToken));

    [AllowAnonymous]
    [HttpPost("revoke-token")]
    public async Task<IActionResult> Revoke(RevokeTokenCommand command, CancellationToken cancellationToken)
    {
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(LogoutCommand command, CancellationToken cancellationToken)
    {
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserResponse>> Me(CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(new GetCurrentUserQuery(), cancellationToken));
}

[ApiController]
[Route("api/v1/categories")]
public sealed class CategoriesController : ControllerBase
{
    private readonly IMediator _mediator;

    public CategoriesController(IMediator mediator) => _mediator = mediator;

    [Authorize(Policy = Permissions.CategoryManage)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateCategoryBody body, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new CreateCategoryCommand(body.Name, body.Slug, body.Description, body.ParentCategoryId), cancellationToken);
        SetETag(result.Version);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(new GetCategoriesQuery(), cancellationToken));

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var category = await _mediator.Send(new GetCategoryByIdQuery(id), cancellationToken);
        if (category is null)
            return NotFound();

        SetETag(category.Version);
        return Ok(category);
    }

    [Authorize(Policy = Permissions.CategoryManage)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateCategoryBody body, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateCategoryCommand(id, RequireVersion(), body.Name, body.Slug, body.Description, body.ParentCategoryId), cancellationToken);
        SetETag(result.Version);
        return Ok(result);
    }

    [Authorize(Policy = Permissions.CategoryManage)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteCategoryCommand(id, RequireVersion()), cancellationToken);
        return NoContent();
    }

    private long RequireVersion()
    {
        if (!ETags.TryParse(Request.Headers.IfMatch.ToString(), out var version))
            throw AppException.PreconditionRequired("If-Match header with the resource version is required.");

        return version;
    }

    private void SetETag(long version) => Response.Headers.ETag = ETags.Format(version);
}

public sealed record CreateCategoryBody(string Name, string? Slug, string? Description, Guid? ParentCategoryId);
public sealed record UpdateCategoryBody(string Name, string? Slug, string? Description, Guid? ParentCategoryId);
