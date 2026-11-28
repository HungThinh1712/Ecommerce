using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reporting.Application.Reports;

namespace Reporting.Api.Controllers;

[ApiController]
[Authorize(Policy = "Reports.Read")]
[Route("api/v1/reports")]
public sealed class ReportsController : ControllerBase
{
    private readonly MediatR.IMediator _mediator;

    public ReportsController(MediatR.IMediator mediator) => _mediator = mediator;

    [HttpGet("sales")]
    public async Task<IActionResult> Sales([FromQuery] DateTime from, [FromQuery] DateTime to, CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(new GetSalesSummaryQuery(from, to), cancellationToken));

    [HttpGet("inventory")]
    public async Task<IActionResult> Inventory(CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(new GetInventoryReportQuery(), cancellationToken));

    [HttpGet("orders")]
    public async Task<IActionResult> Orders([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? status, CancellationToken cancellationToken) =>
        Ok(await _mediator.Send(new GetOrderReportQuery(from, to, status), cancellationToken));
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
                _ => (500, "An unexpected error occurred.")
            };
            if (status >= 500)
                context.RequestServices.GetRequiredService<ILogger<ProblemMiddleware>>().LogError(ex, "Unhandled report request");

            context.Response.StatusCode = status;
            await Results.Problem(title: title, statusCode: status, detail: status >= 500 ? "An unexpected error occurred." : title).ExecuteAsync(context);
        }
    }
}
