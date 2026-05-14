using Microsoft.AspNetCore.Mvc;
using RDM.API.Contracts;
using RDM.Application.Services;
using RDM.Domain.Entities;

namespace RDM.API.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrderController : ControllerBase
{
    private readonly OrderApplicationService _orders;
    private readonly PaymentApplicationService _payments;

    public OrderController(OrderApplicationService orders, PaymentApplicationService payments)
    {
        _orders = orders;
        _payments = payments;
    }

    [HttpPost]
    public ActionResult<OrderResponse> Create(CreateOrderRequest request)
    {
        var order = _orders.PlaceOrder(request.CustomerId);
        return CreatedAtAction(nameof(Create), new { id = order.Id }, ToResponse(order));
    }

    [HttpPost("{id:guid}/items")]
    public ActionResult AddItem(Guid id, AddItemRequest request)
    {
        _orders.AddItemToOrder(id, request.ProductId, request.UnitPrice, request.Quantity);
        return NoContent();
    }

    [HttpDelete("{id:guid}/items/{itemId:guid}")]
    public ActionResult RemoveItem(Guid id, Guid itemId)
    {
        _orders.RemoveItemFromOrder(id, itemId);
        return NoContent();
    }

    [HttpPost("{id:guid}/ship")]
    public ActionResult Ship(Guid id)
    {
        _orders.ShipOrder(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/complete")]
    public ActionResult Complete(Guid id)
    {
        _orders.CompleteOrder(id);
        return NoContent();
    }

    [HttpPut("{id:guid}/discount")]
    public ActionResult ApplyDiscount(Guid id, ApplyDiscountRequest request)
    {
        _orders.ApplyDiscount(id, request.Percentage);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    public ActionResult Cancel(Guid id)
    {
        _orders.CancelOrder(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/refund")]
    public ActionResult<RefundResponse> IssueRefund(Guid id, IssueRefundRequest request)
    {
        var refund = _payments.IssueRefund(id, request.Amount);
        return Ok(new RefundResponse(refund.Id, refund.OrderId, refund.Amount.Amount));
    }

    private static OrderResponse ToResponse(Order order)
    {
        var itemTotal = order.Items.Sum(i => i.UnitPrice.Amount * i.Quantity);
        var discountAmount = order.DiscountPercentage.HasValue ? itemTotal * order.DiscountPercentage.Value / 100 : 0;
        var taxAmount = order.TaxAmount ?? 0;
        return new(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            itemTotal,
            discountAmount,
            taxAmount,
            itemTotal - discountAmount + taxAmount,
            order.Items.Select(i => new OrderItemResponse(i.Id, i.ProductId, i.UnitPrice.Amount, i.Quantity)).ToList());
    }
}
