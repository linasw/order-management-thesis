using RDM.Domain.Entities;
using RDM.Domain.Repositories;

namespace RDM.Infrastructure;

public sealed class InMemoryPaymentRepository : IPaymentRepository
{
    private readonly Dictionary<Guid, Payment> _byOrderId = new();

    public Payment? GetByOrderId(Guid orderId) =>
        _byOrderId.TryGetValue(orderId, out var p) ? p : null;

    public void Save(Payment payment) => _byOrderId[payment.OrderId] = payment;
}
