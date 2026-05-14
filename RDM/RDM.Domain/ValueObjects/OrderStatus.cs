namespace RDM.Domain.ValueObjects;

public sealed record OrderStatus
{
    public static readonly OrderStatus Created = new("Created");
    public static readonly OrderStatus Paid = new("Paid");
    public static readonly OrderStatus Shipped = new("Shipped");
    public static readonly OrderStatus Completed = new("Completed");
    public static readonly OrderStatus Cancelled = new("Cancelled");
    public static readonly OrderStatus Refunded = new("Refunded");

    public string Name { get; }

    private OrderStatus(string name) => Name = name;

    public bool CanTransitionTo(OrderStatus next)
    {
        if (this == Created && next == Paid) return true;
        if (this == Paid && next == Shipped) return true;
        if (this == Shipped && next == Completed) return true;
        if (this == Created && next == Cancelled) return true;
        if (this == Paid && next == Refunded) return true;
        if (this == Completed && next == Refunded) return true;
        return false;
    }

    public OrderStatus TransitionTo(OrderStatus next)
    {
        if (!CanTransitionTo(next))
            throw new InvalidOperationException($"Invalid status transition: {Name} -> {next.Name}.");
        return next;
    }

    public override string ToString() => Name;
}
