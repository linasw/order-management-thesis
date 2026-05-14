using RDM.Domain.ValueObjects;

namespace RDM.Tests.Domain;

public class OrderStatusTests
{
    [Fact]
    public void CanTransition_CreatedToPaid_True()
    {
        Assert.True(OrderStatus.Created.CanTransitionTo(OrderStatus.Paid));
    }

    [Fact]
    public void CanTransition_PaidToShipped_True()
    {
        Assert.True(OrderStatus.Paid.CanTransitionTo(OrderStatus.Shipped));
    }

    [Fact]
    public void CanTransition_ShippedToCompleted_True()
    {
        Assert.True(OrderStatus.Shipped.CanTransitionTo(OrderStatus.Completed));
    }

    [Fact]
    public void CanTransition_CreatedToShipped_False()
    {
        Assert.False(OrderStatus.Created.CanTransitionTo(OrderStatus.Shipped));
    }

    [Fact]
    public void CanTransition_PaidToCreated_False()
    {
        Assert.False(OrderStatus.Paid.CanTransitionTo(OrderStatus.Created));
    }

    [Fact]
    public void TransitionTo_Invalid_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => OrderStatus.Created.TransitionTo(OrderStatus.Completed));
    }

    [Fact]
    public void CanTransition_CreatedToCancelled_True()
    {
        Assert.True(OrderStatus.Created.CanTransitionTo(OrderStatus.Cancelled));
    }

    [Fact]
    public void CanTransition_PaidToCancelled_False()
    {
        Assert.False(OrderStatus.Paid.CanTransitionTo(OrderStatus.Cancelled));
    }
}
