using RDM.Domain.Entities;
using RDM.Domain.Repositories;
using RDM.Domain.ValueObjects;

namespace RDM.Application.Services;

public sealed class OrderApplicationService
{
    private readonly IOrderRepository _orders;

    public OrderApplicationService(IOrderRepository orders) => _orders = orders;

    public Order PlaceOrder(Guid customerId)
    {
        var order = new Order(customerId);
        _orders.Save(order);
        return order;
    }

    public OrderItem AddItemToOrder(Guid orderId, Guid productId, decimal unitPrice, int quantity)
    {
        var order = Load(orderId);
        var item = order.AddItem(productId, new Money(unitPrice), quantity);
        _orders.Save(order);
        return item;
    }

    public void RemoveItemFromOrder(Guid orderId, Guid itemId)
    {
        var order = Load(orderId);
        order.RemoveItem(itemId);
        _orders.Save(order);
    }

    public void ShipOrder(Guid orderId)
    {
        var order = Load(orderId);
        order.Ship();
        _orders.Save(order);
    }

    public void CompleteOrder(Guid orderId)
    {
        var order = Load(orderId);
        order.Complete();
        _orders.Save(order);
    }

    public void ApplyDiscount(Guid orderId, decimal percentage)
    {
        var order = Load(orderId);
        order.ApplyDiscount(percentage);
        _orders.Save(order);
    }

    public void CancelOrder(Guid orderId)
    {
        var order = Load(orderId);
        order.Cancel();
        _orders.Save(order);
    }

    private Order Load(Guid orderId) =>
        _orders.GetById(orderId)
            ?? throw new InvalidOperationException($"Order {orderId} not found.");
}
