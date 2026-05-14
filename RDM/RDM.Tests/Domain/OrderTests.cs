using RDM.Domain.Entities;
using RDM.Domain.ValueObjects;

namespace RDM.Tests.Domain;

public class OrderTests
{
    [Fact]
    public void AddItem_InCreatedState_AddsItem()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(10m), 2);
        Assert.Single(order.Items);
    }

    [Fact]
    public void AddItem_AfterPaid_Throws()
    {
        var order = NewPaidOrder(out _);
        Assert.Throws<InvalidOperationException>(
            () => order.AddItem(Guid.NewGuid(), new Money(5m), 1));
    }

    [Fact]
    public void RemoveItem_InCreatedState_RemovesItem()
    {
        var order = new Order(Guid.NewGuid());
        var item = order.AddItem(Guid.NewGuid(), new Money(10m), 2);
        order.RemoveItem(item.Id);
        Assert.Empty(order.Items);
    }

    [Fact]
    public void RemoveItem_AfterPaid_Throws()
    {
        var order = NewPaidOrder(out var itemId);
        Assert.Throws<InvalidOperationException>(() => order.RemoveItem(itemId));
    }

    [Fact]
    public void CalculateTotal_SumsLineTotals()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(10m), 2);
        order.AddItem(Guid.NewGuid(), new Money(3.5m), 4);
        Assert.Equal(34m, order.CalculateTotal().Amount);
    }

    [Fact]
    public void Pay_WithNoItems_Throws()
    {
        var order = new Order(Guid.NewGuid());
        var payment = new Payment(order.Id, new Money(10m));
        Assert.Throws<InvalidOperationException>(() => order.Pay(payment, 0m));
    }

    [Fact]
    public void Pay_WithAmountLessThanTotal_Throws()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(10m), 1);
        var payment = new Payment(order.Id, new Money(5m));
        Assert.Throws<InvalidOperationException>(() => order.Pay(payment, 0m));
    }

    [Fact]
    public void Pay_WithAmountGreaterThanTotal_Throws()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(10m), 1);
        var payment = new Payment(order.Id, new Money(15m));
        Assert.Throws<InvalidOperationException>(() => order.Pay(payment, 0m));
    }

    [Fact]
    public void Pay_ExactTotal_TransitionsToPaid()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(10m), 2);
        var payment = new Payment(order.Id, new Money(20m));
        order.Pay(payment, 0m);
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(payment.Id, order.PaymentId);
    }

    [Fact]
    public void Pay_Twice_Throws()
    {
        var order = NewPaidOrder(out _);
        var second = new Payment(order.Id, new Money(20m));
        Assert.Throws<InvalidOperationException>(() => order.Pay(second, 0m));
    }

    [Fact]
    public void Ship_BeforePaid_Throws()
    {
        var order = new Order(Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() => order.Ship());
    }

    [Fact]
    public void Ship_AfterPaid_TransitionsToShipped()
    {
        var order = NewPaidOrder(out _);
        order.Ship();
        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Fact]
    public void Complete_BeforeShipped_Throws()
    {
        var order = NewPaidOrder(out _);
        Assert.Throws<InvalidOperationException>(() => order.Complete());
    }

    [Fact]
    public void Complete_AfterShipped_TransitionsToCompleted()
    {
        var order = NewPaidOrder(out _);
        order.Ship();
        order.Complete();
        Assert.Equal(OrderStatus.Completed, order.Status);
    }

    [Fact]
    public void ApplyDiscount_InCreatedState_SetsDiscountPercentage()
    {
        var order = new Order(Guid.NewGuid());
        order.ApplyDiscount(10m);
        Assert.Equal(10m, order.DiscountPercentage);
    }

    [Fact]
    public void ApplyDiscount_AfterPaid_Throws()
    {
        var order = NewPaidOrder(out _);
        Assert.Throws<InvalidOperationException>(() => order.ApplyDiscount(10m));
    }

    [Fact]
    public void ApplyDiscount_ZeroPercentage_Throws()
    {
        var order = new Order(Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => order.ApplyDiscount(0m));
    }

    [Fact]
    public void ApplyDiscount_NegativePercentage_Throws()
    {
        var order = new Order(Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => order.ApplyDiscount(-5m));
    }

    [Fact]
    public void ApplyDiscount_Over100_Throws()
    {
        var order = new Order(Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => order.ApplyDiscount(101m));
    }

    [Fact]
    public void ApplyDiscount_ReplacesExistingDiscount()
    {
        var order = new Order(Guid.NewGuid());
        order.ApplyDiscount(10m);
        order.ApplyDiscount(20m);
        Assert.Equal(20m, order.DiscountPercentage);
    }

    [Fact]
    public void CalculateTotal_WithDiscount_ReducesTotal()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(10m), 2); // 20 total
        order.ApplyDiscount(10m); // 10% off → 18
        Assert.Equal(18m, order.CalculateTotal().Amount);
    }

    [Fact]
    public void Cancel_InCreatedState_TransitionsToCancelled()
    {
        var order = new Order(Guid.NewGuid());
        order.Cancel();
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void Cancel_AfterPaid_Throws()
    {
        var order = NewPaidOrder(out _);
        Assert.Throws<InvalidOperationException>(() => order.Cancel());
    }

    [Fact]
    public void Refund_InPaidState_SetsRefundedAndStoresId()
    {
        var order = NewPaidOrder(out _);
        var refund = new Refund(order.Id, new Money(20m));
        order.Refund(refund);
        Assert.Equal(OrderStatus.Refunded, order.Status);
        Assert.Equal(refund.Id, order.RefundId);
    }

    [Fact]
    public void Refund_InCompletedState_Succeeds()
    {
        var order = NewPaidOrder(out _);
        order.Ship();
        order.Complete();
        var refund = new Refund(order.Id, new Money(20m));
        order.Refund(refund);
        Assert.Equal(OrderStatus.Refunded, order.Status);
    }

    [Fact]
    public void Refund_InCreatedState_Throws()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(10m), 2);
        var refund = new Refund(order.Id, new Money(20m));
        Assert.Throws<InvalidOperationException>(() => order.Refund(refund));
    }

    [Fact]
    public void Refund_InCancelledState_Throws()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(10m), 2);
        order.Cancel();
        var refund = new Refund(order.Id, new Money(20m));
        Assert.Throws<InvalidOperationException>(() => order.Refund(refund));
    }

    [Fact]
    public void Refund_ZeroAmount_Throws()
    {
        var order = NewPaidOrder(out _);
        var refund = new Refund(order.Id, new Money(0m));
        Assert.Throws<ArgumentException>(() => order.Refund(refund));
    }

    [Fact]
    public void Refund_ExceedsTotal_Throws()
    {
        var order = NewPaidOrder(out _);
        var refund = new Refund(order.Id, new Money(21m));
        Assert.Throws<InvalidOperationException>(() => order.Refund(refund));
    }

    [Fact]
    public void Refund_ExactlyTotal_Succeeds()
    {
        var order = NewPaidOrder(out _);
        var refund = new Refund(order.Id, new Money(20m));
        order.Refund(refund);
        Assert.Equal(OrderStatus.Refunded, order.Status);
    }

    [Fact]
    public void NoModificationAfterRefund_AddItemThrows()
    {
        var order = NewPaidOrder(out _);
        var refund = new Refund(order.Id, new Money(20m));
        order.Refund(refund);
        Assert.Throws<InvalidOperationException>(
            () => order.AddItem(Guid.NewGuid(), new Money(5m), 1));
    }

    [Fact]
    public void Pay_WithTaxRate_StoresTaxAmountAndRate()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(100m), 1);
        var payment = new Payment(order.Id, new Money(110m)); // 10% tax on 100
        order.Pay(payment, 10m);
        Assert.Equal(10m, order.TaxRate);
        Assert.Equal(10m, order.TaxAmount);
    }

    [Fact]
    public void Pay_WithDiscountAndTax_AppliesTaxOnPostDiscountTotal()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(100m), 1);
        order.ApplyDiscount(10m); // 10% discount → 90
        var payment = new Payment(order.Id, new Money(99m)); // 10% tax on 90 = 9 → 99
        order.Pay(payment, 10m);
        Assert.Equal(9m, order.TaxAmount);
    }

    [Fact]
    public void Pay_WithAmountExcludingTax_Throws()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(100m), 1);
        var payment = new Payment(order.Id, new Money(100m)); // missing 10% tax
        Assert.Throws<InvalidOperationException>(() => order.Pay(payment, 10m));
    }

    [Fact]
    public void Refund_WithTaxApplied_AllowsRefundUpToPostTaxTotal()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(100m), 1);
        order.Pay(new Payment(order.Id, new Money(110m)), 10m);
        var refund = new Refund(order.Id, new Money(110m));
        order.Refund(refund);
        Assert.Equal(OrderStatus.Refunded, order.Status);
    }

    [Fact]
    public void Refund_WithTaxApplied_ExceedsPostTaxTotal_Throws()
    {
        var order = new Order(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), new Money(100m), 1);
        order.Pay(new Payment(order.Id, new Money(110m)), 10m);
        var refund = new Refund(order.Id, new Money(111m));
        Assert.Throws<InvalidOperationException>(() => order.Refund(refund));
    }

    private static Order NewPaidOrder(out Guid itemId)
    {
        var order = new Order(Guid.NewGuid());
        var item = order.AddItem(Guid.NewGuid(), new Money(10m), 2);
        itemId = item.Id;
        order.Pay(new Payment(order.Id, new Money(20m)), 0m);
        return order;
    }
}
