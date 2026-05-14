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

    public OrderController(OrderApplicationService orders) => _orders = orders;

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

    private static OrderResponse ToResponse(Order order) =>
        new(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            order.CalculateTotal().Amount,
            order.Items.Select(i => new OrderItemResponse(i.Id, i.ProductId, i.UnitPrice.Amount, i.Quantity)).ToList());
}
