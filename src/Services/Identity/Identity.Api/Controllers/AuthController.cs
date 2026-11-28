using FluentValidation;
using Identity.Application.Common;
using Identity.Application.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Api.Controllers;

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
            var (status, title, code) = ex switch
            {
                ValidationException => (400, "One or more validation errors occurred.", "validation"),
                AppException app => (app.StatusCode, app.Message, app.Code),
                _ => (500, "An unexpected error occurred.", "server_error")
            };
            if (status >= 500)
                context.RequestServices.GetRequiredService<ILogger<ProblemMiddleware>>().LogError(ex, "Unhandled identity request");

            context.Response.StatusCode = status;
            await Results.Problem(title: title, statusCode: status, detail: status >= 500 ? "An unexpected error occurred." : title, extensions: new Dictionary<string, object?> { ["code"] = code }).ExecuteAsync(context);
        }
    }
}
