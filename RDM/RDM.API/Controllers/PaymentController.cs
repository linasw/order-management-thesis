using Microsoft.AspNetCore.Mvc;
using RDM.API.Contracts;
using RDM.Application.Services;

namespace RDM.API.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentController : ControllerBase
{
    private readonly PaymentApplicationService _payments;

    public PaymentController(PaymentApplicationService payments) => _payments = payments;

    [HttpPost]
    public ActionResult<PaymentResponse> Process(ProcessPaymentRequest request)
    {
        var payment = _payments.ProcessPayment(request.OrderId, request.Amount);
        return Ok(new PaymentResponse(payment.Id, payment.OrderId, payment.Amount.Amount));
    }
}
