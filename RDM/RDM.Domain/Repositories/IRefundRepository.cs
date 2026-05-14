using RDM.Domain.Entities;

namespace RDM.Domain.Repositories;

public interface IRefundRepository
{
    Refund? GetByOrderId(Guid orderId);
    void Save(Refund refund);
}
