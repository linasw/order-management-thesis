using ADM.Application.Services;
using ADM.Domain.Entities;
using ADM.Domain.Enums;
using ADM.Infrastructure;

namespace ADM.Tests;

public class OrderItemServiceTests
{
    [Fact]
    public void AddItem_PositiveQuantity_PersistsItem()
    {
        var repo = new InMemoryOrderItemRepository();
        var sut = new OrderItemService(repo);
        var order = NewOrder(OrderStatus.Created);

        var item = sut.AddItem(order, Guid.NewGuid(), 5m, 2);

        Assert.Contains(item, order.Items);
        Assert.Single(repo.GetByOrderId(order.Id));
    }

    [Fact]
    public void AddItem_NonPositiveQuantity_Throws()
    {
        var sut = new OrderItemService(new InMemoryOrderItemRepository());
        var order = NewOrder(OrderStatus.Created);

        Assert.Throws<ArgumentException>(() => sut.AddItem(order, Guid.NewGuid(), 5m, 0));
    }

    [Fact]
    public void AddItem_NegativeUnitPrice_Throws()
    {
        var sut = new OrderItemService(new InMemoryOrderItemRepository());
        var order = NewOrder(OrderStatus.Created);

        Assert.Throws<ArgumentException>(() => sut.AddItem(order, Guid.NewGuid(), -1m, 2));
    }

    [Fact]
    public void AddItem_OrderNotInCreated_Throws()
    {
        var sut = new OrderItemService(new InMemoryOrderItemRepository());
        var order = NewOrder(OrderStatus.Paid);

        Assert.Throws<InvalidOperationException>(
            () => sut.AddItem(order, Guid.NewGuid(), 5m, 2));
    }

    [Fact]
    public void RemoveItem_OrderNotInCreated_Throws()
    {
        var sut = new OrderItemService(new InMemoryOrderItemRepository());
        var order = NewOrder(OrderStatus.Created);
        var item = sut.AddItem(order, Guid.NewGuid(), 5m, 2);
        order.Status = OrderStatus.Paid;

        Assert.Throws<InvalidOperationException>(() => sut.RemoveItem(order, item.Id));
    }

    private static Order NewOrder(OrderStatus status) =>
        new()
        {
            Id = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            Status = status,
            Items = new List<OrderItem>()
        };
}
