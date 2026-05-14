using ADM.Application.Settings;
using ADM.Domain.Entities;
using ADM.Domain.Enums;
using ADM.Domain.Repositories;
using Microsoft.Extensions.Options;

namespace ADM.Application.Services;

public sealed class PaymentService
{
    private readonly IOrderRepository _orders;
    private readonly IPaymentRepository _payments;
    private readonly IRefundRepository _refunds;
    private readonly decimal _taxRate;

    public PaymentService(IOrderRepository orders, IPaymentRepository payments, IRefundRepository refunds, IOptions<TaxSettings> taxSettings)
    {
        _orders = orders;
        _payments = payments;
        _refunds = refunds;
        _taxRate = taxSettings.Value.Rate;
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

        var taxAmount = order.Total * _taxRate / 100;
        var finalTotal = order.Total + taxAmount;
        if (amount != finalTotal)
            throw new InvalidOperationException("Payment amount must equal the order total exactly.");

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            Amount = amount
        };
        _payments.Save(payment);

        order.TaxRate = _taxRate;
        order.TaxAmount = taxAmount;
        order.PaymentId = payment.Id;
        order.Status = OrderStatus.Paid;
        _orders.Save(order);

        return payment;
    }

    public Refund IssueRefund(Guid orderId, decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Refund amount must be positive.");
        var order = _orders.GetById(orderId)
            ?? throw new InvalidOperationException($"Order {orderId} not found.");
        if (order.Status != OrderStatus.Paid && order.Status != OrderStatus.Completed)
            throw new InvalidOperationException("A refund can only be issued for a Paid or Completed order.");
        if (_refunds.GetByOrderId(orderId) is not null)
            throw new InvalidOperationException("Order already has a refund.");
        if (amount > order.Total + (order.TaxAmount ?? 0))
            throw new InvalidOperationException("Refund amount cannot exceed the order total.");
        var refund = new Refund { Id = Guid.NewGuid(), OrderId = orderId, Amount = amount };
        _refunds.Save(refund);
        order.Status = OrderStatus.Refunded;
        _orders.Save(order);
        return refund;
    }
}
