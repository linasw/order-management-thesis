namespace RDM.Domain.ValueObjects;

public readonly record struct Money
{
    public decimal Amount { get; }

    public Money(decimal amount)
    {
        if (amount < 0)
            throw new ArgumentException("Money amount must be non-negative.", nameof(amount));
        Amount = amount;
    }

    public static Money Zero => new(0);

    public Money Add(Money other) => new(Amount + other.Amount);

    public Money Multiply(int factor)
    {
        if (factor < 0)
            throw new ArgumentException("Factor must be non-negative.", nameof(factor));
        return new Money(Amount * factor);
    }

    public override string ToString() => Amount.ToString("F2");
}
