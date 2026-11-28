using Ecommerce.Http;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Api.Payments;
using Payment.Api.Constants;

namespace Payment.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/payments")]
public sealed class PaymentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly PaymentStore _payments;

    public PaymentsController(IMediator mediator, PaymentStore payments)
    {
        _mediator = mediator;
        _payments = payments;
    }

    [HttpPost]
    public async Task<IActionResult> Charge(ChargePaymentCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return result.Created
            ? CreatedAtAction(nameof(Get), new { id = result.Receipt.PaymentId }, result.Receipt)
            : Ok(result.Receipt);
    }

    [HttpGet("{id:guid}")]
    public IActionResult Get(Guid id)
    {
        var receipt = _payments.Find(id) ?? throw ApiException.NotFound(PaymentErrors.NotFound, "Payment was not found.");
        return Ok(receipt);
    }
}
