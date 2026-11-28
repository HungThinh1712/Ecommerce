using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Api.Payments;

namespace Payment.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/payments")]
public sealed class PaymentsController : ControllerBase
{
    private readonly PaymentStore _payments;

    public PaymentsController(PaymentStore payments) => _payments = payments;

    [HttpPost]
    public IActionResult Charge(ChargeRequest request)
    {
        var receipt = _payments.Charge(request);
        return Ok(receipt);
    }

    [HttpGet("{id:guid}")]
    public IActionResult Get(Guid id)
    {
        var receipt = _payments.Find(id);
        return receipt is null ? NotFound() : Ok(receipt);
    }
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
        catch (PaymentRejectedException ex)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await Results.Problem(title: ex.Message, statusCode: StatusCodes.Status400BadRequest).ExecuteAsync(context);
        }
    }
}
