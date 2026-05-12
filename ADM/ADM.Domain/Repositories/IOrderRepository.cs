using ADM.Domain.Entities;

namespace ADM.Domain.Repositories;

public interface IOrderRepository
{
    Order? GetById(Guid id);
    void Save(Order order);
}
