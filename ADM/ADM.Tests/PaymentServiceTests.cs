using ADM.Application.Services;
using ADM.Domain.Enums;
using ADM.Infrastructure;

namespace ADM.Tests;

public class PaymentServiceTests
{
    [Fact]
    public void ProcessPayment_ExactAmount_TransitionsToPaid()
    {
        var (sut, orderSvc, orderRepo, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 2);

        sut.ProcessPayment(order.Id, 20m);

        Assert.Equal(OrderStatus.Paid, orderRepo.GetById(order.Id)!.Status);
    }

    [Fact]
    public void ProcessPayment_AmountLessThanTotal_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 2);

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 19m));
    }

    [Fact]
    public void ProcessPayment_AmountGreaterThanTotal_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 2);

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 21m));
    }

    [Fact]
    public void ProcessPayment_NoItems_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 10m));
    }

    [Fact]
    public void ProcessPayment_Twice_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 1);
        sut.ProcessPayment(order.Id, 10m);

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 10m));
    }

    [Fact]
    public void ProcessPayment_OrderNotFound_Throws()
    {
        var (sut, _, _, _, _) = Build();
        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(Guid.NewGuid(), 10m));
    }

    [Fact]
    public void IssueRefund_PaidOrder_PersistsRefundAndTransitionsState()
    {
        var (sut, orderSvc, orderRepo, _, refundRepo) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 2);
        sut.ProcessPayment(order.Id, 20m);

        var refund = sut.IssueRefund(order.Id, 20m);

        Assert.Equal(OrderStatus.Refunded, orderRepo.GetById(order.Id)!.Status);
        Assert.Equal(refund.Id, refundRepo.GetByOrderId(order.Id)!.Id);
    }

    [Fact]
    public void IssueRefund_CompletedOrder_Succeeds()
    {
        var (sut, orderSvc, orderRepo, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 2);
        sut.ProcessPayment(order.Id, 20m);
        orderSvc.ShipOrder(order.Id);
        orderSvc.CompleteOrder(order.Id);

        sut.IssueRefund(order.Id, 20m);

        Assert.Equal(OrderStatus.Refunded, orderRepo.GetById(order.Id)!.Status);
    }

    [Fact]
    public void IssueRefund_ZeroAmount_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 2);
        sut.ProcessPayment(order.Id, 20m);

        Assert.Throws<ArgumentException>(() => sut.IssueRefund(order.Id, 0m));
    }

    [Fact]
    public void IssueRefund_ExceedsTotal_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 2);
        sut.ProcessPayment(order.Id, 20m);

        Assert.Throws<InvalidOperationException>(() => sut.IssueRefund(order.Id, 21m));
    }

    [Fact]
    public void IssueRefund_OrderNotFound_Throws()
    {
        var (sut, _, _, _, _) = Build();
        Assert.Throws<InvalidOperationException>(() => sut.IssueRefund(Guid.NewGuid(), 10m));
    }

    [Fact]
    public void IssueRefund_AlreadyRefunded_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 2);
        sut.ProcessPayment(order.Id, 20m);
        sut.IssueRefund(order.Id, 20m);

        Assert.Throws<InvalidOperationException>(() => sut.IssueRefund(order.Id, 20m));
    }

    [Fact]
    public void IssueRefund_CreatedOrder_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 10m, 2);

        Assert.Throws<InvalidOperationException>(() => sut.IssueRefund(order.Id, 20m));
    }

    private static (PaymentService payments, OrderService orders, InMemoryOrderRepository orderRepo, InMemoryPaymentRepository paymentRepo, InMemoryRefundRepository refundRepo) Build()
    {
        var orderRepo = new InMemoryOrderRepository();
        var itemRepo = new InMemoryOrderItemRepository();
        var paymentRepo = new InMemoryPaymentRepository();
        var refundRepo = new InMemoryRefundRepository();
        var itemSvc = new OrderItemService(itemRepo);
        var orderSvc = new OrderService(orderRepo, itemSvc);
        var paymentSvc = new PaymentService(orderRepo, paymentRepo, refundRepo);
        return (paymentSvc, orderSvc, orderRepo, paymentRepo, refundRepo);
    }
}
