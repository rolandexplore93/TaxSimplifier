using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces;

/// <summary>
/// Service interface for referral system operations
/// </summary>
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
    Task<ReferralCode?> ValidateReferralCodeAsync(string code);

    // Referral Tracking
    /// <summary>
    /// Tracks a new referral relationship when a user signs up with a code
    /// </summary>
    Task<ReferralTracking> TrackReferralAsync(Guid referralCodeId, Guid referrerId, Guid refereeId, string referralCode);

    /// <summary>
    /// Records account activation milestone and optionally credits activation bonus
    /// </summary>
    Task CreditActivationBonusAsync(Guid refereeId);

    /// <summary>
    /// Credits subscription bonus when referee subscribes to a service
    /// </summary>
    Task CreditSubscriptionBonusAsync(Guid refereeId, ServiceType serviceType, Guid subscriptionId);

    // Account Management
    /// <summary>
    /// Gets or creates a referral account for a user
    /// </summary>
    Task<ReferralAccount> GetOrCreateReferralAccountAsync(Guid userId);

    /// <summary>
    /// Gets user's referral statistics
    /// </summary>
    Task<ReferralAccount?> GetReferralAccountAsync(Guid userId);

    // Queries
    /// <summary>
    /// Gets all referrals made by a user
    /// </summary>
    Task<IEnumerable<ReferralTracking>> GetUserReferralsAsync(Guid userId);

    /// <summary>
    /// Gets all transactions for a user
    /// </summary>
    Task<IEnumerable<ReferralTransaction>> GetUserTransactionsAsync(Guid userId, int page = 1, int pageSize = 20);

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
    /// Updates reward tier configuration
    /// </summary>
    Task<ReferralRewardTier> UpdateRewardTierAsync(Guid tierId, decimal newAmount, bool isActive);

    /// <summary>
    /// Manually credits bonus to a user (admin operation)
    /// </summary>
    Task<ReferralTransaction> ManualCreditBonusAsync(Guid userId, decimal amount, string notes);

    /// <summary>
    /// Processes pending transactions and moves them to available balance
    /// </summary>
    Task ProcessPendingTransactionsAsync();
}
