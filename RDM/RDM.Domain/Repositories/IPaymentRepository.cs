using RDM.Domain.Entities;

namespace RDM.Domain.Repositories;

public interface IPaymentRepository
{
    Payment? GetByOrderId(Guid orderId);
    void Save(Payment payment);
}
