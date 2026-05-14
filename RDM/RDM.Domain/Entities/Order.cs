using RDM.Domain.ValueObjects;

namespace RDM.Domain.Entities;

public sealed class Order
{
    private readonly List<OrderItem> _items = new();

    public Guid Id { get; }
    public Guid CustomerId { get; }
    public OrderStatus Status { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public Guid? PaymentId { get; private set; }
    public Guid? RefundId { get; private set; }
    public decimal? DiscountPercentage { get; private set; }
    public decimal? TaxRate { get; private set; }
    public decimal? TaxAmount { get; private set; }

    public Order(Guid customerId)
    {
        Id = Guid.NewGuid();
        CustomerId = customerId;
        Status = OrderStatus.Created;
    }

    public OrderItem AddItem(Guid productId, Money unitPrice, int quantity)
    {
        if (Status != OrderStatus.Created)
            throw new InvalidOperationException("Items can only be added while the order is in Created state.");
        var item = new OrderItem(Id, productId, unitPrice, quantity);
        _items.Add(item);
        return item;
    }

    public void RemoveItem(Guid itemId)
    {
        if (Status != OrderStatus.Created)
            throw new InvalidOperationException("Items can only be removed while the order is in Created state.");
        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new InvalidOperationException("Item not found in order.");
        _items.Remove(item);
    }

    public void ApplyDiscount(decimal percentage)
    {
        if (Status != OrderStatus.Created)
            throw new InvalidOperationException("Discount can only be applied while the order is in Created state.");
        if (percentage <= 0 || percentage > 100)
            throw new ArgumentException("Discount percentage must be between 0 (exclusive) and 100 (inclusive).");
        DiscountPercentage = percentage;
    }

    public Money CalculateTotal()
    {
        var itemTotal = _items.Aggregate(Money.Zero, (acc, i) => acc.Add(i.LineTotal()));
        if (DiscountPercentage is null) return itemTotal;
        return new Money(itemTotal.Amount * (1 - DiscountPercentage.Value / 100));
    }

    public void Pay(Payment payment, decimal taxRate)
    {
        if (Status != OrderStatus.Created)
            throw new InvalidOperationException("Order can only be paid while in Created state.");
        if (_items.Count == 0)
            throw new InvalidOperationException("Order must have at least one item before payment.");
        if (PaymentId is not null)
            throw new InvalidOperationException("Order already has a payment.");
        if (payment.OrderId != Id)
            throw new InvalidOperationException("Payment does not belong to this order.");
        var postDiscountTotal = CalculateTotal().Amount;
        var taxAmount = postDiscountTotal * taxRate / 100;
        if (payment.Amount.Amount != postDiscountTotal + taxAmount)
            throw new InvalidOperationException("Payment amount must equal the order total exactly.");
        TaxRate = taxRate;
        TaxAmount = taxAmount;
        PaymentId = payment.Id;
        Status = Status.TransitionTo(OrderStatus.Paid);
    }

    public void Ship() => Status = Status.TransitionTo(OrderStatus.Shipped);

    public void Complete() => Status = Status.TransitionTo(OrderStatus.Completed);

    public void Cancel() => Status = Status.TransitionTo(OrderStatus.Cancelled);

    public void Refund(Refund refund)
    {
        if (refund.Amount.Amount <= 0)
            throw new ArgumentException("Refund amount must be positive.");
        if (refund.Amount.Amount > CalculateTotal().Amount + (TaxAmount ?? 0))
            throw new InvalidOperationException("Refund amount cannot exceed the order total.");
        Status = Status.TransitionTo(OrderStatus.Refunded);
        RefundId = refund.Id;
    }
}
