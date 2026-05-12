using RDM.Domain.Entities;
using RDM.Domain.Repositories;

namespace RDM.Infrastructure;

public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<Guid, Order> _store = new();

    public Order? GetById(Guid id) =>
        _store.TryGetValue(id, out var order) ? order : null;

    public void Save(Order order) => _store[order.Id] = order;
}
