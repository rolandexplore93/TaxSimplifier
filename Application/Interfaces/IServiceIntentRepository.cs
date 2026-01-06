using Domain.Entities;

namespace Application.Interfaces;

public interface IServiceIntentRepository : IRepositoryCrud<ServiceIntent, Guid>
{
    Task<ServiceIntent?> GetByUserIdAndServiceTypeAsync(Guid userId, Domain.Enums.ServiceType serviceType, int taxYear);
    Task<ServiceIntent?> GetPendingByUserIdAsync(Guid userId);
}
