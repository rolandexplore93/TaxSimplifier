using Domain.Entities;

namespace Application.Interfaces;

public interface IReferralTrackingRepository : IRepositoryCrud<ReferralTracking, Guid>
{
    /// <summary>
    /// Get tracking record by referee ID
    /// </summary>
    Task<ReferralTracking?> GetByRefereeIdAsync(Guid refereeId);

    /// <summary>
    /// Get all trackings for a referrer (user who owns the code)
    /// </summary>
    Task<IEnumerable<ReferralTracking>> GetByReferrerIdAsync(Guid referrerId);

    /// <summary>
    /// Check if a user has already been referred
    /// </summary>
    Task<bool> IsUserReferredAsync(Guid userId);
}
