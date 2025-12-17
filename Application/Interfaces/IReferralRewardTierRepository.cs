using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces;

public interface IReferralRewardTierRepository : IRepositoryCrud<ReferralRewardTier, Guid>
{
    /// <summary>
    /// Get reward tier by service type
    /// </summary>
    Task<ReferralRewardTier?> GetByServiceTypeAsync(ServiceType serviceType);

    /// <summary>
    /// Get all active reward tiers
    /// </summary>
    Task<IEnumerable<ReferralRewardTier>> GetActiveTiersAsync();
}
