using RDM.Application.Services;
using RDM.Domain.ValueObjects;
using RDM.Infrastructure;

namespace RDM.Tests.Application;

public class OrderApplicationServiceTests
{
    [Fact]
    public void PlaceOrder_SavesAndReturnsOrder()
    {
        var repo = new InMemoryOrderRepository();
        var sut = new OrderApplicationService(repo);

        var order = sut.PlaceOrder(Guid.NewGuid());

        Assert.NotNull(repo.GetById(order.Id));
        Assert.Equal(OrderStatus.Created, order.Status);
    }

    [Fact]
    public void AddItemToOrder_Persists()
    {
        var repo = new InMemoryOrderRepository();
        var sut = new OrderApplicationService(repo);
        var order = sut.PlaceOrder(Guid.NewGuid());

        sut.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 3);

        Assert.Single(repo.GetById(order.Id)!.Items);
    }

    [Fact]
    public void RemoveItemFromOrder_Persists()
    {
        var repo = new InMemoryOrderRepository();
        var sut = new OrderApplicationService(repo);
        var order = sut.PlaceOrder(Guid.NewGuid());
        var item = sut.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 3);

        sut.RemoveItemFromOrder(order.Id, item.Id);

        Assert.Empty(repo.GetById(order.Id)!.Items);
    }

    [Fact]
    public void ShipOrder_RequiresPaidStatus()
    {
        var repo = new InMemoryOrderRepository();
        var sut = new OrderApplicationService(repo);
        var order = sut.PlaceOrder(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() => sut.ShipOrder(order.Id));
    }
}
