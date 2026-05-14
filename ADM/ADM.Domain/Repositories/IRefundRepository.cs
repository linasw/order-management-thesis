using ADM.Domain.Entities;

namespace ADM.Domain.Repositories;

public interface IRefundRepository
{
    Refund? GetByOrderId(Guid orderId);
    void Save(Refund refund);
}
