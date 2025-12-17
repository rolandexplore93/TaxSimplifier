using Domain.Entities;

namespace Application.Interfaces;

public interface IReferralAccountRepository : IRepositoryCrud<ReferralAccount, Guid>
{
    /// <summary>
    /// Get referral account by user ID
    /// </summary>
    Task<ReferralAccount?> GetByUserIdAsync(Guid userId);

    /// <summary>
    /// Update account balances (atomic operation)
    /// </summary>
    Task UpdateBalancesAsync(Guid userId, decimal pendingDelta, decimal availableDelta, decimal earnedDelta);
}
