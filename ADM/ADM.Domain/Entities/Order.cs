using ADM.Domain.Enums;

namespace ADM.Domain.Entities;

public sealed class Order
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public OrderStatus Status { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public decimal Total { get; set; }
    public Guid? PaymentId { get; set; }
    public decimal? DiscountPercentage { get; set; }
    public decimal? TaxRate { get; set; }
    public decimal? TaxAmount { get; set; }
}
