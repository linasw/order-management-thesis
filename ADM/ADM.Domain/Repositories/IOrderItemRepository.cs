using ADM.Domain.Entities;

namespace ADM.Domain.Repositories;

public interface IOrderItemRepository
{
    IReadOnlyCollection<OrderItem> GetByOrderId(Guid orderId);
    void Save(OrderItem item);
    void Delete(Guid itemId);
}
