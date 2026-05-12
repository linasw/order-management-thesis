using ADM.Domain.Entities;
using ADM.Domain.Enums;
using ADM.Domain.Repositories;

namespace ADM.Application.Services;

public sealed class OrderItemService
{
    private readonly IOrderItemRepository _items;

    public OrderItemService(IOrderItemRepository items) => _items = items;

    public OrderItem AddItem(Order order, Guid productId, decimal unitPrice, int quantity)
    {
        if (order.Status != OrderStatus.Created)
            throw new InvalidOperationException("Items can only be added while the order is in Created state.");
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive.", nameof(quantity));
        if (unitPrice < 0)
            throw new ArgumentException("Unit price must be non-negative.", nameof(unitPrice));

        var item = new OrderItem
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            ProductId = productId,
            UnitPrice = unitPrice,
            Quantity = quantity
        };
        order.Items.Add(item);
        _items.Save(item);
        return item;
    }

    public void RemoveItem(Order order, Guid itemId)
    {
        if (order.Status != OrderStatus.Created)
            throw new InvalidOperationException("Items can only be removed while the order is in Created state.");
        var item = order.Items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new InvalidOperationException("Item not found in order.");
        order.Items.Remove(item);
        _items.Delete(item.Id);
    }
}
