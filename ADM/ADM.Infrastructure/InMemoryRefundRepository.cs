using ADM.Domain.Entities;
using ADM.Domain.Repositories;

namespace ADM.Infrastructure;

public sealed class InMemoryRefundRepository : IRefundRepository
{
    private readonly Dictionary<Guid, Refund> _store = new();

    public Refund? GetByOrderId(Guid orderId) => _store.TryGetValue(orderId, out var r) ? r : null;

    public void Save(Refund refund) => _store[refund.OrderId] = refund;
}
