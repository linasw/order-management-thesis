using RDM.Domain.ValueObjects;

namespace RDM.Tests.Domain;

public class MoneyTests
{
    [Fact]
    public void Constructor_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Money(-1m));
    }

    [Fact]
    public void Constructor_ZeroAmount_Allowed()
    {
        var money = new Money(0m);
        Assert.Equal(0m, money.Amount);
    }

    [Fact]
    public void Multiply_NegativeFactor_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Money(10m).Multiply(-2));
    }

    [Fact]
    public void Add_ReturnsSum()
    {
        Assert.Equal(15m, new Money(5m).Add(new Money(10m)).Amount);
    }
}
