using RDM.Application.Services;
using RDM.Domain.ValueObjects;
using RDM.Infrastructure;

namespace RDM.Tests.Application;

public class PaymentApplicationServiceTests
{
    [Fact]
    public void ProcessPayment_ExactAmount_TransitionsOrderToPaid()
    {
        var orders = new InMemoryOrderRepository();
        var payments = new InMemoryPaymentRepository();
        var refunds = new InMemoryRefundRepository();
        var orderSvc = new OrderApplicationService(orders);
        var sut = new PaymentApplicationService(orders, payments, refunds);

        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);

        var payment = sut.ProcessPayment(order.Id, 20m);

        Assert.Equal(OrderStatus.Paid, orders.GetById(order.Id)!.Status);
        Assert.Equal(payment.Id, payments.GetByOrderId(order.Id)!.Id);
    }

    [Fact]
    public void ProcessPayment_AmountLessThanTotal_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 19m));
    }

    [Fact]
    public void ProcessPayment_AmountGreaterThanTotal_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 21m));
    }

    [Fact]
    public void ProcessPayment_Twice_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);
        sut.ProcessPayment(order.Id, 20m);

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 20m));
    }

    [Fact]
    public void IssueRefund_PaidOrder_PersistsRefundAndTransitionsState()
    {
        var (sut, orderSvc, orders, _, refunds) = Build();
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);
        sut.ProcessPayment(order.Id, 20m);

        var refund = sut.IssueRefund(order.Id, 20m);

        Assert.Equal(OrderStatus.Refunded, orders.GetById(order.Id)!.Status);
        Assert.Equal(refund.Id, refunds.GetByOrderId(order.Id)!.Id);
    }

    [Fact]
    public void IssueRefund_CompletedOrder_Succeeds()
    {
        var (sut, orderSvc, orders, _, _) = Build();
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);
        sut.ProcessPayment(order.Id, 20m);
        orderSvc.ShipOrder(order.Id);
        orderSvc.CompleteOrder(order.Id);

        sut.IssueRefund(order.Id, 20m);

        Assert.Equal(OrderStatus.Refunded, orders.GetById(order.Id)!.Status);
    }

    [Fact]
    public void IssueRefund_ZeroAmount_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);
        sut.ProcessPayment(order.Id, 20m);

        Assert.Throws<ArgumentException>(() => sut.IssueRefund(order.Id, 0m));
    }

    [Fact]
    public void IssueRefund_ExceedsTotal_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build();
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);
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
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);
        sut.ProcessPayment(order.Id, 20m);
        sut.IssueRefund(order.Id, 20m);

        Assert.Throws<InvalidOperationException>(() => sut.IssueRefund(order.Id, 20m));
    }

    private static (PaymentApplicationService payments, OrderApplicationService orders, InMemoryOrderRepository orderRepo, InMemoryPaymentRepository paymentRepo, InMemoryRefundRepository refundRepo) Build()
    {
        var orderRepo = new InMemoryOrderRepository();
        var paymentRepo = new InMemoryPaymentRepository();
        var refundRepo = new InMemoryRefundRepository();
        return (new PaymentApplicationService(orderRepo, paymentRepo, refundRepo),
                new OrderApplicationService(orderRepo),
                orderRepo,
                paymentRepo,
                refundRepo);
    }
}
