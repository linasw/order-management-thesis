using RDM.Domain.ValueObjects;

namespace RDM.Domain.Entities;

public sealed class Refund
{
    public Guid Id { get; }
    public Guid OrderId { get; }
    public Money Amount { get; }

    public Refund(Guid orderId, Money amount)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        Amount = amount;
    }
}
