using RDM.Domain.ValueObjects;

namespace RDM.Domain.Entities;

public sealed class OrderItem
{
    public Guid Id { get; }
    public Guid OrderId { get; }
    public Guid ProductId { get; }
    public Money UnitPrice { get; }
    public int Quantity { get; }

    internal OrderItem(Guid orderId, Guid productId, Money unitPrice, int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive.", nameof(quantity));
        Id = Guid.NewGuid();
        OrderId = orderId;
        ProductId = productId;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public Money LineTotal() => UnitPrice.Multiply(Quantity);
}
