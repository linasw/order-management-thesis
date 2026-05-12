using RDM.Domain.Entities;
using RDM.Domain.Repositories;
using RDM.Domain.ValueObjects;

namespace RDM.Application.Services;

public sealed class PaymentApplicationService
{
    private readonly IOrderRepository _orders;
    private readonly IPaymentRepository _payments;

    public PaymentApplicationService(IOrderRepository orders, IPaymentRepository payments)
    {
        _orders = orders;
        _payments = payments;
    }

    public Payment ProcessPayment(Guid orderId, decimal amount)
    {
        var order = _orders.GetById(orderId)
            ?? throw new InvalidOperationException($"Order {orderId} not found.");
        var payment = new Payment(orderId, new Money(amount));
        order.Pay(payment);
        _payments.Save(payment);
        _orders.Save(order);
        return payment;
    }
}
