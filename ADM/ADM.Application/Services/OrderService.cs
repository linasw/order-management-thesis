using ADM.Domain.Entities;
using ADM.Domain.Enums;
using ADM.Domain.Repositories;

namespace ADM.Application.Services;

public sealed class OrderService
{
    private readonly IOrderRepository _orders;
    private readonly OrderItemService _items;

    public OrderService(IOrderRepository orders, OrderItemService items)
    {
        _orders = orders;
        _items = items;
    }

    public Order CreateOrder(Guid customerId)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            Status = OrderStatus.Created,
            Items = new List<OrderItem>(),
            Total = 0m
        };
        _orders.Save(order);
        return order;
    }

    public OrderItem AddItem(Guid orderId, Guid productId, decimal unitPrice, int quantity)
    {
        var order = Load(orderId);
        var item = _items.AddItem(order, productId, unitPrice, quantity);
        order.Total = CalculateTotal(order);
        _orders.Save(order);
        return item;
    }

    public void RemoveItem(Guid orderId, Guid itemId)
    {
        var order = Load(orderId);
        _items.RemoveItem(order, itemId);
        order.Total = CalculateTotal(order);
        _orders.Save(order);
    }

    public void TransitionStatus(Guid orderId, OrderStatus newStatus)
    {
        var order = Load(orderId);
        if (!IsValidTransition(order.Status, newStatus))
            throw new InvalidOperationException($"Invalid status transition: {order.Status} -> {newStatus}.");
        order.Status = newStatus;
        _orders.Save(order);
    }

    public void ShipOrder(Guid orderId) => TransitionStatus(orderId, OrderStatus.Shipped);

    public void CompleteOrder(Guid orderId) => TransitionStatus(orderId, OrderStatus.Completed);

    public void CancelOrder(Guid orderId) => TransitionStatus(orderId, OrderStatus.Cancelled);

    public void ApplyDiscount(Guid orderId, decimal percentage)
    {
        var order = Load(orderId);
        if (order.Status != OrderStatus.Created)
            throw new InvalidOperationException("Discount can only be applied while the order is in Created state.");
        if (percentage <= 0 || percentage > 100)
            throw new ArgumentException("Discount percentage must be between 0 (exclusive) and 100 (inclusive).");
        order.DiscountPercentage = percentage;
        order.Total = CalculateTotal(order);
        _orders.Save(order);
    }

    private Order Load(Guid orderId) =>
        _orders.GetById(orderId)
            ?? throw new InvalidOperationException($"Order {orderId} not found.");

    private static decimal CalculateTotal(Order order)
    {
        var itemTotal = order.Items.Sum(i => i.UnitPrice * i.Quantity);
        if (order.DiscountPercentage is null) return itemTotal;
        return itemTotal * (1 - order.DiscountPercentage.Value / 100);
    }

    private static bool IsValidTransition(OrderStatus from, OrderStatus to) =>
        (from, to) switch
        {
            (OrderStatus.Created, OrderStatus.Paid) => true,
            (OrderStatus.Paid, OrderStatus.Shipped) => true,
            (OrderStatus.Shipped, OrderStatus.Completed) => true,
            (OrderStatus.Created, OrderStatus.Cancelled) => true,
            _ => false
        };
}
