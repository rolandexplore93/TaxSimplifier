using Domain.Entities;

namespace Application.Interfaces;

public interface IReferralCodeRepository : IRepositoryCrud<ReferralCode, Guid>
{
    /// <summary>
    /// Get referral code by the code string
    /// </summary>
    Task<ReferralCode?> GetByCodeAsync(string code);

    /// <summary>
    /// Get referral code by user ID
    /// </summary>
    Task<ReferralCode?> GetByUserIdAsync(Guid userId);

    /// <summary>
    /// Check if a code already exists
    /// </summary>
    Task<bool> CodeExistsAsync(string code);
}
