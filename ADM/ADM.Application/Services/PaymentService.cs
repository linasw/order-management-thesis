using ADM.Domain.Entities;
using ADM.Domain.Enums;
using ADM.Domain.Repositories;

namespace ADM.Application.Services;

public sealed class PaymentService
{
    private readonly IOrderRepository _orders;
    private readonly IPaymentRepository _payments;

    public PaymentService(IOrderRepository orders, IPaymentRepository payments)
    {
        _orders = orders;
        _payments = payments;
    }

    public Payment ProcessPayment(Guid orderId, decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Payment amount must be positive.", nameof(amount));

        var order = _orders.GetById(orderId)
            ?? throw new InvalidOperationException($"Order {orderId} not found.");

        if (order.Status != OrderStatus.Created)
            throw new InvalidOperationException("Order can only be paid while in Created state.");
        if (order.Items.Count == 0)
            throw new InvalidOperationException("Order must have at least one item before payment.");
        if (order.PaymentId is not null || _payments.GetByOrderId(orderId) is not null)
            throw new InvalidOperationException("Order already has a payment.");
        if (amount != order.Total)
            throw new InvalidOperationException("Payment amount must equal the order total exactly.");

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            Amount = amount
        };
        _payments.Save(payment);

        order.PaymentId = payment.Id;
        order.Status = OrderStatus.Paid;
        _orders.Save(order);

        return payment;
    }
}
