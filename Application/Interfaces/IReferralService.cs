using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces;

public interface IReferralService
{
    // Referral Code Management
    /// <summary>
    /// Generates a unique referral code for a user
    /// </summary>
    Task<ReferralCode> GenerateReferralCodeAsync(Guid userId);
    /// <summary>
    /// Gets a user's referral code
    /// </summary>
    Task<ReferralCode?> GetUserReferralCodeAsync(Guid userId);
    /// <summary>
    /// Validates a referral code and returns it if valid
    /// </summary>
    Task<ReferralCode?> GetValidReferralCodeAsync(string code);

    // Bonus Credits
    /// <summary>
    /// Credits activation bonus when referee confirms their email.
    /// Checks CreditActivationBonus setting before crediting.
    /// </summary>
    /// <param name="referrerId">The user who referred (receives the bonus)</param>
    /// <param name="refereeId">The user who was referred (triggered the bonus)</param>
    /// <param name="referralCode">The referral code that was used</param>
    Task CreditActivationBonusToReferrerAsync(Guid referrerId, Guid refereeId, string referralCode);
    /// <summary>
    /// Credits subscription bonus when referee subscribes to a service
    /// </summary>
    /// <param name="referrerId">The user who referred (receives the bonus)</param>
    /// <param name="refereeId">The user who was referred (triggered the bonus)</param>
    /// <param name="referralCode">The referral code that was used</param>
    /// <param name="serviceType">Type of service subscribed</param>
    /// <param name="subscriptionId">The subscription ID</param>
    Task CreditSubscriptionBonusAsync(Guid referrerId, Guid refereeId, string referralCode, ServiceType serviceType, Guid subscriptionId);

    // Account Management
    /// <summary>
    /// Gets or creates a referral account for a user
    /// </summary>
    Task<ReferralAccount> GetOrCreateReferralAccountAsync(Guid userId);
    /// <summary>
    /// Gets user's referral account
    /// </summary>
    Task<ReferralAccount?> GetReferralAccountAsync(Guid userId);

    // Queries
    /// <summary>
    /// Gets all bonus transactions for a user
    /// </summary>
    Task<IEnumerable<ReferralTracking>> GetUserBonusTransactionsAsync(Guid userId, int page = 1, int pageSize = 20);
    /// <summary>
    /// Gets reward tier for a service type
    /// </summary>
    Task<ReferralRewardTier?> GetRewardTierAsync(ServiceType serviceType);
    /// <summary>
    /// Gets all reward tiers
    /// </summary>
    Task<IEnumerable<ReferralRewardTier>> GetAllRewardTiersAsync();

    // Admin Operations
    /// <summary>
    /// Updates reward tier configuration (partial update)
    /// </summary>
    Task<ReferralRewardTier> UpdateRewardTierAsync(Guid tierId, decimal? rewardAmount, ServiceType? serviceType, bool? isActive, string? description);
    /// <summary>
    /// Manually credits bonus to a user (admin operation)
    /// </summary>
    //Task<ReferralTracking> ManualCreditBonusAsync(Guid userId, decimal amount, string notes);
    /// <summary>
    /// Processes pending bonus transactions and moves them to available balance
    /// </summary>
    //Task ProcessPendingTransactionsAsync();
}
