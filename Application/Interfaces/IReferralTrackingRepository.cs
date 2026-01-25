using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces;

public class ReferralRecordInfo
{
    public Guid RefereeId { get; set; }
    public string RefereeName { get; set; } = string.Empty;
    public ReferralBonusType BonusType { get; set; }
    public DateTime DateInitiated { get; set; }
    public ReferralTransactionStatus Status { get; set; }
    public decimal BonusAmountEarned { get; set; }
}

public interface IReferralTrackingRepository : IRepositoryCrud<ReferralTracking, Guid>
{
    /// <summary>
    /// Get all bonus transactions for a user (referrer)
    /// </summary>
    Task<IEnumerable<ReferralTracking>> GetByUserIdAsync(Guid userId, int page = 1, int pageSize = 100);

    /// <summary>
    /// Get referral records with referee names for dashboard
    /// </summary>
    Task<IEnumerable<ReferralRecordInfo>> GetReferralRecordsWithUserInfoAsync(Guid userId);

    /// <summary>
    /// Check if activation bonus has already been credited for a referee
    /// </summary>
    Task<bool> IsActivationBonusAlreadyCreditedAsync(Guid referrerId, Guid refereeId);

    /// <summary>
    /// Check if subscription bonus has already been credited
    /// </summary>
    //Task<bool> IsSubscriptionBonusCreditedAsync(Guid subscriptionId);

    /// <summary>
    /// Get pending transactions for processing
    /// </summary>
    Task<IEnumerable<ReferralTracking>> GetPendingTransactionsAsync();

    /// <summary>
    /// Get total referrals count for a user (distinct referees)
    /// </summary>
    Task<int> GetTotalReferralsCountAsync(Guid userId);

    /// <summary>
    /// Get active referrals count (referees who have subscribed)
    /// </summary>
    Task<int> GetActiveReferralsCountAsync(Guid userId);
}
