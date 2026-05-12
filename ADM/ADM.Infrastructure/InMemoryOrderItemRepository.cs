using ADM.Domain.Entities;
using ADM.Domain.Repositories;

namespace ADM.Infrastructure;

public sealed class InMemoryOrderItemRepository : IOrderItemRepository
{
    private readonly Dictionary<Guid, OrderItem> _store = new();

    public IReadOnlyCollection<OrderItem> GetByOrderId(Guid orderId) =>
        _store.Values.Where(i => i.OrderId == orderId).ToList();

    public void Save(OrderItem item) => _store[item.Id] = item;

    public void Delete(Guid itemId) => _store.Remove(itemId);
}
