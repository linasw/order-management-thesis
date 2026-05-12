using RDM.Domain.Entities;

namespace RDM.Domain.Repositories;

public interface IOrderRepository
{
    Order? GetById(Guid id);
    void Save(Order order);
}
