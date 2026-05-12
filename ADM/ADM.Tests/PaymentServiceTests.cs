using ADM.Application.Services;
using ADM.Domain.Enums;
using ADM.Infrastructure;

namespace ADM.Tests;

public class PaymentServiceTests
{
    [Fact]
    public void ProcessPayment_ExactAmount_TransitionsToPaid()
    {
        var (sut, orderSvc, orderRepo, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 2);

        sut.ProcessPayment(order.Id, 20m);

        Assert.Equal(OrderStatus.Paid, orderRepo.GetById(order.Id)!.Status);
    }

    [Fact]
    public void ProcessPayment_AmountLessThanTotal_Throws()
    {
        var (sut, orderSvc, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 2);

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 19m));
    }

    [Fact]
    public void ProcessPayment_AmountGreaterThanTotal_Throws()
    {
        var (sut, orderSvc, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 2);

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 21m));
    }

    [Fact]
    public void ProcessPayment_NoItems_Throws()
    {
        var (sut, orderSvc, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 10m));
    }

    [Fact]
    public void ProcessPayment_Twice_Throws()
    {
        var (sut, orderSvc, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 1);
        sut.ProcessPayment(order.Id, 10m);

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 10m));
    }

    [Fact]
    public void ProcessPayment_OrderNotFound_Throws()
    {
        var (sut, _, _, _) = Build();
        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(Guid.NewGuid(), 10m));
    }

    private static (PaymentService payments, OrderService orders, InMemoryOrderRepository orderRepo, InMemoryPaymentRepository paymentRepo) Build()
    {
        var orderRepo = new InMemoryOrderRepository();
        var itemRepo = new InMemoryOrderItemRepository();
        var paymentRepo = new InMemoryPaymentRepository();
        var itemSvc = new OrderItemService(itemRepo);
        var orderSvc = new OrderService(orderRepo, itemSvc);
        var paymentSvc = new PaymentService(orderRepo, paymentRepo);
        return (paymentSvc, orderSvc, orderRepo, paymentRepo);
    }
}
