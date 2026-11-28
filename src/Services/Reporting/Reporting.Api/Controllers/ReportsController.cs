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
