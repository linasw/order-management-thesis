using ADM.Domain.Entities;

namespace ADM.Domain.Repositories;

public interface IPaymentRepository
{
    Payment? GetByOrderId(Guid orderId);
    void Save(Payment payment);
}
