using Microsoft.Extensions.Options;
using RDM.Application.Services;
using RDM.Application.Settings;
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
        var sut = new PaymentApplicationService(orders, payments, refunds, Options.Create(new TaxSettings { Rate = 0 }));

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

    [Fact]
    public void ProcessPayment_WithTaxRate_StoresTaxOnOrder()
    {
        var (sut, orderSvc, orders, _, _) = Build(taxRate: 10m);
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 100m, 1);

        sut.ProcessPayment(order.Id, 110m); // 10% of 100 = 10 → 110

        var saved = orders.GetById(order.Id)!;
        Assert.Equal(10m, saved.TaxRate);
        Assert.Equal(10m, saved.TaxAmount);
    }

    [Fact]
    public void ProcessPayment_WithDiscountAndTax_UsesPostDiscountTotalAsTaxBase()
    {
        var (sut, orderSvc, orders, _, _) = Build(taxRate: 10m);
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 100m, 1);
        orderSvc.ApplyDiscount(order.Id, 10m); // 10% discount → 90

        sut.ProcessPayment(order.Id, 99m); // 10% of 90 = 9 → 99

        var saved = orders.GetById(order.Id)!;
        Assert.Equal(9m, saved.TaxAmount);
    }

    [Fact]
    public void IssueRefund_WithTaxApplied_AllowsRefundUpToFinalTotal()
    {
        var (sut, orderSvc, orders, _, _) = Build(taxRate: 10m);
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 100m, 1);
        sut.ProcessPayment(order.Id, 110m);

        sut.IssueRefund(order.Id, 110m);

        Assert.Equal(OrderStatus.Refunded, orders.GetById(order.Id)!.Status);
    }

    [Fact]
    public void IssueRefund_WithTaxApplied_ExceedsFinalTotal_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build(taxRate: 10m);
        var order = orderSvc.PlaceOrder(Guid.NewGuid());
        orderSvc.AddItemToOrder(order.Id, Guid.NewGuid(), 100m, 1);
        sut.ProcessPayment(order.Id, 110m);

        Assert.Throws<InvalidOperationException>(() => sut.IssueRefund(order.Id, 111m));
    }

    private static (PaymentApplicationService payments, OrderApplicationService orders, InMemoryOrderRepository orderRepo, InMemoryPaymentRepository paymentRepo, InMemoryRefundRepository refundRepo) Build(decimal taxRate = 0m)
    {
        var orderRepo = new InMemoryOrderRepository();
        var paymentRepo = new InMemoryPaymentRepository();
        var refundRepo = new InMemoryRefundRepository();
        return (new PaymentApplicationService(orderRepo, paymentRepo, refundRepo, Options.Create(new TaxSettings { Rate = taxRate })),
                new OrderApplicationService(orderRepo),
                orderRepo,
                paymentRepo,
                refundRepo);
    }
}
