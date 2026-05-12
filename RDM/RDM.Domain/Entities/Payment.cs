using RDM.Domain.ValueObjects;

namespace RDM.Domain.Entities;

public sealed class Payment
{
    public Guid Id { get; }
    public Guid OrderId { get; }
    public Money Amount { get; }

    public Payment(Guid orderId, Money amount)
    {
        if (amount.Amount <= 0)
            throw new ArgumentException("Payment amount must be positive.", nameof(amount));
        Id = Guid.NewGuid();
        OrderId = orderId;
        Amount = amount;
    }
}
