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
        var orderSvc = new OrderApplicationService(orders);
        var sut = new PaymentApplicationService(orders, payments);

        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);

        var payment = sut.ProcessPayment(order.Id, 20m);

        Assert.Equal(OrderStatus.Paid, orders.GetById(order.Id)!.Status);
        Assert.Equal(payment.Id, payments.GetByOrderId(order.Id)!.Id);
    }

    [Fact]
    public void ProcessPayment_AmountLessThanTotal_Throws()
    {
        var (sut, orderSvc) = Build();
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 19m));
    }

    [Fact]
    public void ProcessPayment_AmountGreaterThanTotal_Throws()
    {
        var (sut, orderSvc) = Build();
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 21m));
    }

    [Fact]
    public void ProcessPayment_Twice_Throws()
    {
        var (sut, orderSvc) = Build();
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 10m, 2);
        sut.ProcessPayment(order.Id, 20m);

        Assert.Throws<InvalidOperationException>(() => sut.ProcessPayment(order.Id, 20m));
    }

    private static (PaymentApplicationService payments, OrderApplicationService orders) Build()
    {
        var orderRepo = new InMemoryOrderRepository();
        var paymentRepo = new InMemoryPaymentRepository();
        return (new PaymentApplicationService(orderRepo, paymentRepo),
                new OrderApplicationService(orderRepo));
    }
}
