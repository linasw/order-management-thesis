using Microsoft.Extensions.Options;
using RDM.Application.Settings;
using RDM.Domain.Entities;
using RDM.Domain.Repositories;
using RDM.Domain.ValueObjects;

namespace RDM.Application.Services;

public sealed class PaymentApplicationService
{
    private readonly IOrderRepository _orders;
    private readonly IPaymentRepository _payments;
    private readonly IRefundRepository _refunds;
    private readonly decimal _taxRate;

    public PaymentApplicationService(IOrderRepository orders, IPaymentRepository payments, IRefundRepository refunds, IOptions<TaxSettings> taxSettings)
    {
        _orders = orders;
        _payments = payments;
        _refunds = refunds;
        _taxRate = taxSettings.Value.Rate;
    }

    public Payment ProcessPayment(Guid orderId, decimal amount)
    {
        var order = _orders.GetById(orderId)
            ?? throw new InvalidOperationException($"Order {orderId} not found.");
        var payment = new Payment(orderId, new Money(amount));
        order.Pay(payment, _taxRate);
        _payments.Save(payment);
        _orders.Save(order);
        return payment;
    }

    public Refund IssueRefund(Guid orderId, decimal amount)
    {
        var order = _orders.GetById(orderId)
            ?? throw new InvalidOperationException($"Order {orderId} not found.");
        if (_refunds.GetByOrderId(orderId) is not null)
            throw new InvalidOperationException("Order already has a refund.");
        var refund = new Refund(orderId, new Money(amount));
        order.Refund(refund);
        _refunds.Save(refund);
        _orders.Save(order);
        return refund;
    }
}
