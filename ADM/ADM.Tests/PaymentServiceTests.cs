using ADM.Application.Services;
using ADM.Application.Settings;
using ADM.Domain.Enums;
using ADM.Infrastructure;
using Microsoft.Extensions.Options;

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

    [Fact]
    public void ProcessPayment_WithTaxRate_StoresTaxOnOrder()
    {
        var (sut, orderSvc, orderRepo, _, _) = Build(taxRate: 10m);
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 100m, 1);

        sut.ProcessPayment(order.Id, 110m); // 10% of 100 = 10 → 110

        var saved = orderRepo.GetById(order.Id)!;
        Assert.Equal(10m, saved.TaxRate);
        Assert.Equal(10m, saved.TaxAmount);
    }

    [Fact]
    public void ProcessPayment_WithDiscountAndTax_UsesPostDiscountTotalAsTaxBase()
    {
        var (sut, orderSvc, orderRepo, _, _) = Build(taxRate: 10m);
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 100m, 1);
        orderSvc.ApplyDiscount(order.Id, 10m); // 10% discount → 90

        sut.ProcessPayment(order.Id, 99m); // 10% of 90 = 9 → 99

        var saved = orderRepo.GetById(order.Id)!;
        Assert.Equal(9m, saved.TaxAmount);
    }

    [Fact]
    public void IssueRefund_WithTaxApplied_AllowsRefundUpToFinalTotal()
    {
        var (sut, orderSvc, orderRepo, _, _) = Build(taxRate: 10m);
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 100m, 1);
        sut.ProcessPayment(order.Id, 110m);

        sut.IssueRefund(order.Id, 110m);

        Assert.Equal(OrderStatus.Refunded, orderRepo.GetById(order.Id)!.Status);
    }

    [Fact]
    public void IssueRefund_WithTaxApplied_ExceedsFinalTotal_Throws()
    {
        var (sut, orderSvc, _, _, _) = Build(taxRate: 10m);
        var order = orderSvc.CreateOrder(Guid.NewGuid());
        orderSvc.AddItem(order.Id, Guid.NewGuid(), 100m, 1);
        sut.ProcessPayment(order.Id, 110m);

        Assert.Throws<InvalidOperationException>(() => sut.IssueRefund(order.Id, 111m));
    }

    private static (PaymentService payments, OrderService orders, InMemoryOrderRepository orderRepo, InMemoryPaymentRepository paymentRepo, InMemoryRefundRepository refundRepo) Build(decimal taxRate = 0m)
    {
        var orderRepo = new InMemoryOrderRepository();
        var itemRepo = new InMemoryOrderItemRepository();
        var paymentRepo = new InMemoryPaymentRepository();
        var refundRepo = new InMemoryRefundRepository();
        var itemSvc = new OrderItemService(itemRepo);
        var orderSvc = new OrderService(orderRepo, itemSvc);
        var paymentSvc = new PaymentService(orderRepo, paymentRepo, refundRepo, Options.Create(new TaxSettings { Rate = taxRate }));
        return (paymentSvc, orderSvc, orderRepo, paymentRepo, refundRepo);
    }
}
