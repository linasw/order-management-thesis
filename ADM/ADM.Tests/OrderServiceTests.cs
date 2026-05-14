using ADM.Application.Services;
using ADM.Application.Settings;
using ADM.Domain.Enums;
using ADM.Infrastructure;
using Microsoft.Extensions.Options;

namespace ADM.Tests;

public class OrderServiceTests
{
    [Fact]
    public void CreateOrder_StartsInCreatedState()
    {
        var sut = Build(out _, out _, out _);
        var order = sut.CreateOrder(Guid.NewGuid());

        Assert.Equal(OrderStatus.Created, order.Status);
        Assert.Empty(order.Items);
        Assert.Equal(0m, order.Total);
    }

    [Fact]
    public void AddItem_InCreatedState_AddsItemAndUpdatesTotal()
    {
        var sut = Build(out var orderRepo, out _, out _);
        var order = sut.CreateOrder(Guid.NewGuid());

        sut.AddItem(order.Id, Guid.NewGuid(), 10m, 2);
        sut.AddItem(order.Id, Guid.NewGuid(), 3.5m, 4);

        var saved = orderRepo.GetById(order.Id)!;
        Assert.Equal(2, saved.Items.Count);
        Assert.Equal(34m, saved.Total);
    }

    [Fact]
    public void AddItem_NegativeQuantity_Throws()
    {
        var sut = Build(out _, out _, out _);
        var order = sut.CreateOrder(Guid.NewGuid());

        Assert.Throws<ArgumentException>(() => sut.AddItem(order.Id, Guid.NewGuid(), 10m, -1));
    }

    [Fact]
    public void AddItem_AfterPaid_Throws()
    {
        var sut = Build(out _, out _, out var paymentSvc);
        var order = sut.CreateOrder(Guid.NewGuid());
        sut.AddItem(order.Id, Guid.NewGuid(), 10m, 1);
        paymentSvc.ProcessPayment(order.Id, 10m);

        Assert.Throws<InvalidOperationException>(
            () => sut.AddItem(order.Id, Guid.NewGuid(), 5m, 1));
    }

    [Fact]
    public void RemoveItem_InCreatedState_RemovesAndUpdatesTotal()
    {
        var sut = Build(out var orderRepo, out _, out _);
        var order = sut.CreateOrder(Guid.NewGuid());
        var item = sut.AddItem(order.Id, Guid.NewGuid(), 10m, 2);

        sut.RemoveItem(order.Id, item.Id);

        var saved = orderRepo.GetById(order.Id)!;
        Assert.Empty(saved.Items);
        Assert.Equal(0m, saved.Total);
    }

    [Fact]
    public void TransitionStatus_CreatedToShipped_Throws()
    {
        var sut = Build(out _, out _, out _);
        var order = sut.CreateOrder(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(
            () => sut.TransitionStatus(order.Id, OrderStatus.Shipped));
    }

    [Fact]
    public void ShipOrder_BeforePaid_Throws()
    {
        var sut = Build(out _, out _, out _);
        var order = sut.CreateOrder(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() => sut.ShipOrder(order.Id));
    }

    [Fact]
    public void Lifecycle_CreatedPaidShippedCompleted_Succeeds()
    {
        var sut = Build(out var orderRepo, out _, out var paymentSvc);
        var order = sut.CreateOrder(Guid.NewGuid());
        sut.AddItem(order.Id, Guid.NewGuid(), 10m, 1);
        paymentSvc.ProcessPayment(order.Id, 10m);
        sut.ShipOrder(order.Id);
        sut.CompleteOrder(order.Id);

        Assert.Equal(OrderStatus.Completed, orderRepo.GetById(order.Id)!.Status);
    }

    [Fact]
    public void ApplyDiscount_InCreatedState_SetsDiscountAndRecalculatesTotal()
    {
        var sut = Build(out var orderRepo, out _, out _);
        var order = sut.CreateOrder(Guid.NewGuid());
        sut.AddItem(order.Id, Guid.NewGuid(), 10m, 2); // 20 total

        sut.ApplyDiscount(order.Id, 10m); // 10% off → 18

        var saved = orderRepo.GetById(order.Id)!;
        Assert.Equal(10m, saved.DiscountPercentage);
        Assert.Equal(18m, saved.Total);
    }

    [Fact]
    public void ApplyDiscount_AfterPaid_Throws()
    {
        var sut = Build(out _, out _, out var paymentSvc);
        var order = sut.CreateOrder(Guid.NewGuid());
        sut.AddItem(order.Id, Guid.NewGuid(), 10m, 1);
        paymentSvc.ProcessPayment(order.Id, 10m);

        Assert.Throws<InvalidOperationException>(() => sut.ApplyDiscount(order.Id, 10m));
    }

    [Fact]
    public void ApplyDiscount_ZeroPercentage_Throws()
    {
        var sut = Build(out _, out _, out _);
        var order = sut.CreateOrder(Guid.NewGuid());

        Assert.Throws<ArgumentException>(() => sut.ApplyDiscount(order.Id, 0m));
    }

    [Fact]
    public void ApplyDiscount_NegativePercentage_Throws()
    {
        var sut = Build(out _, out _, out _);
        var order = sut.CreateOrder(Guid.NewGuid());

        Assert.Throws<ArgumentException>(() => sut.ApplyDiscount(order.Id, -5m));
    }

    [Fact]
    public void ApplyDiscount_Over100_Throws()
    {
        var sut = Build(out _, out _, out _);
        var order = sut.CreateOrder(Guid.NewGuid());

        Assert.Throws<ArgumentException>(() => sut.ApplyDiscount(order.Id, 101m));
    }

    [Fact]
    public void ApplyDiscount_ReplacesExistingDiscount()
    {
        var sut = Build(out var orderRepo, out _, out _);
        var order = sut.CreateOrder(Guid.NewGuid());
        sut.ApplyDiscount(order.Id, 10m);

        sut.ApplyDiscount(order.Id, 20m);

        Assert.Equal(20m, orderRepo.GetById(order.Id)!.DiscountPercentage);
    }

    [Fact]
    public void CancelOrder_InCreatedState_TransitionsToCancelled()
    {
        var sut = Build(out var orderRepo, out _, out _);
        var order = sut.CreateOrder(Guid.NewGuid());

        sut.CancelOrder(order.Id);

        Assert.Equal(OrderStatus.Cancelled, orderRepo.GetById(order.Id)!.Status);
    }

    [Fact]
    public void CancelOrder_AfterPaid_Throws()
    {
        var sut = Build(out _, out _, out var paymentSvc);
        var order = sut.CreateOrder(Guid.NewGuid());
        sut.AddItem(order.Id, Guid.NewGuid(), 10m, 1);
        paymentSvc.ProcessPayment(order.Id, 10m);

        Assert.Throws<InvalidOperationException>(() => sut.CancelOrder(order.Id));
    }

    private static OrderService Build(
        out InMemoryOrderRepository orderRepo,
        out InMemoryOrderItemRepository itemRepo,
        out PaymentService paymentSvc)
    {
        orderRepo = new InMemoryOrderRepository();
        itemRepo = new InMemoryOrderItemRepository();
        var paymentRepo = new InMemoryPaymentRepository();
        var refundRepo = new InMemoryRefundRepository();
        var itemSvc = new OrderItemService(itemRepo);
        paymentSvc = new PaymentService(orderRepo, paymentRepo, refundRepo, Options.Create(new TaxSettings { Rate = 0 }));
        return new OrderService(orderRepo, itemSvc);
    }
}
