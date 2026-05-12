using ADM.API.Contracts;
using ADM.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace ADM.API.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentController : ControllerBase
{
    private readonly PaymentService _payments;

    public PaymentController(PaymentService payments) => _payments = payments;

    [HttpPost]
    public ActionResult<PaymentResponse> Process(ProcessPaymentRequest request)
    {
        var payment = _payments.ProcessPayment(request.OrderId, request.Amount);
        return Ok(new PaymentResponse(payment.Id, payment.OrderId, payment.Amount));
    }
}
