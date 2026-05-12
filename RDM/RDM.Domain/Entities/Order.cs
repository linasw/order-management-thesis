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

    public Money CalculateTotal() =>
        _items.Aggregate(Money.Zero, (acc, i) => acc.Add(i.LineTotal()));

    public void Pay(Payment payment)
    {
        if (Status != OrderStatus.Created)
            throw new InvalidOperationException("Order can only be paid while in Created state.");
        if (_items.Count == 0)
            throw new InvalidOperationException("Order must have at least one item before payment.");
        if (PaymentId is not null)
            throw new InvalidOperationException("Order already has a payment.");
        if (payment.OrderId != Id)
            throw new InvalidOperationException("Payment does not belong to this order.");
        if (payment.Amount.Amount != CalculateTotal().Amount)
            throw new InvalidOperationException("Payment amount must equal the order total exactly.");
        PaymentId = payment.Id;
        Status = Status.TransitionTo(OrderStatus.Paid);
    }

    public void Ship() => Status = Status.TransitionTo(OrderStatus.Shipped);

    public void Complete() => Status = Status.TransitionTo(OrderStatus.Completed);
}
