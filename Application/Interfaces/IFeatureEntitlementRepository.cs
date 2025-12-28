using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces;

public interface IFeatureEntitlementRepository : IRepositoryCrud<FeatureEntitlement, Guid>
{
    Task<IEnumerable<FeatureEntitlement>> GetBySubscriptionIdAsync(Guid subscriptionId);
    Task<FeatureEntitlement?> GetBySubscriptionAndFeatureAsync(Guid subscriptionId, FeatureKey featureKey);
}
