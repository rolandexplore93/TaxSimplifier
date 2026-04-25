using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Options;
using System.Text;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace Infrastructure.Services;

/// <summary>
/// Implements referral system business logic
/// </summary>
public class ReferralService : IReferralService
{
    private readonly IReferralCodeRepository _codeRepository;
    private readonly IReferralRewardTierRepository _tierRepository;
    private readonly IReferralTrackingRepository _trackingRepository;
    private readonly IReferralAccountRepository _accountRepository;
    private readonly ILoggerManager _logger;
    private readonly ReferralSettings _referralSettings;
    private static readonly char[] _codeCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789".ToCharArray();

    public ReferralService(
        IReferralCodeRepository codeRepository,
        IReferralRewardTierRepository tierRepository,
        IReferralTrackingRepository trackingRepository,
        IReferralAccountRepository accountRepository,
        ILoggerManager logger,
        IOptions<ReferralSettings> referralSettings)
    {
        _codeRepository = codeRepository;
        _tierRepository = tierRepository;
        _trackingRepository = trackingRepository;
        _accountRepository = accountRepository;
        _logger = logger;
        _referralSettings = referralSettings.Value;
    }

    #region Referral Code Management

    public async Task<ReferralCode> GenerateReferralCodeAsync(Guid userId)
    {
        // Check if user already has a code
        var existingCode = await _codeRepository.GetByUserIdAsync(userId);
        if (existingCode != null)
        {
            throw new InvalidOperationException($"User {userId} already has a referral code");
        }

        // Generate unique code
        string code;
        int attempts = 0;
        const int maxAttempts = 10;

        do
        {
            code = GenerateUniqueCode();
            attempts++;

            if (attempts >= maxAttempts)
            {
                throw new InvalidOperationException($"User {userId}: failed to generate unique referral code after multiple attempts");
            }
        }
        while (await _codeRepository.CodeExistsAsync(code));

        // Create referral code
        var referralCode = new ReferralCode
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            Code = code,
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            TimesUsed = 0
        };

        await _codeRepository.CreateAsync(referralCode);
        _logger.LogInfo("User {UserId}: referral code {Code} created", userId, code);

        // Create referral account
        var account = new ReferralAccount
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            PendingBalance = 0,
            AvailableBalance = 0,
            TotalEarned = 0,
            TotalWithdrawn = 0,
            TotalReferrals = 0,
            ActiveReferrals = 0,
            CreatedAt = DateTime.UtcNow
        };

        await _accountRepository.CreateAsync(account);
        _logger.LogInfo("User {UserId}: referral account created", userId);

        return referralCode;
    }

    public async Task<ReferralCode?> GetUserReferralCodeAsync(Guid userId)
    {
        return await _codeRepository.GetByUserIdAsync(userId);
    }

    public async Task<ReferralCode?> GetValidReferralCodeAsync(string code)
    {
        var referralCode = await _codeRepository.GetByCodeAsync(code);
        return referralCode != null && referralCode.IsValid() ? referralCode : null;
    }

    private string GenerateUniqueCode()
    {
        var random = new Random();
        var code = new StringBuilder(8);

        for (int i = 0; i < 8; i++)
        {
            code.Append(_codeCharacters[random.Next(_codeCharacters.Length)]);
        }

        return code.ToString();
    }

    #endregion

    #region Bonus Credits

    public async Task CreditActivationBonusToReferrerAsync(Guid referrerId, Guid refereeId, string referralCode)
    {
        if (!_referralSettings.CreditActivationBonus)
        {
            _logger.LogInfo("User {ReferrerId}: activation bonus is disabled in settings by Support. Skipping bonus credit", referrerId);
            return;
        }

        if (await _trackingRepository.IsActivationBonusAlreadyCreditedAsync(referrerId, refereeId))
        {
            _logger.LogWarning("User {RefereeId}: account activation bonus already credited referrer {ReferrerId}", refereeId, referrerId);
            return;
        }

        // Get activation reward tier
        var tier = await _tierRepository.GetByServiceTypeAsync(ServiceType.Activation);
        if (tier == null || !tier.IsActive || tier.RewardAmount <= 0)
        {
            _logger.LogInfo("Account activation bonus not configured or inactive in DB");
            return;
        }

        // Create tracking record
        var tracking = new ReferralTracking
        {
            Id = UUID.CreateVersion7(),
            UserId = referrerId,
            ReferralCode = referralCode,
            ReferThisUser = refereeId,
            ReferralBonusType = ReferralBonusType.AccountActivation,
            ServiceType = ServiceType.Activation,
            BonusAmountEarned = tier.RewardAmount,
            Status = ReferralTransactionStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        await _trackingRepository.CreateAsync(tracking);
        _logger.LogInfo("User {RefereeId}: referral tracking record created for Referrer {ReferrerId}", refereeId, referrerId);

        try
        {
            // Update referrer account record
            var account = await GetOrCreateReferralAccountAsync(referrerId);
            account.AvailableBalance += tier.RewardAmount;
            account.TotalReferrals = await _trackingRepository.GetTotalReferralsCountAsync(referrerId);
            account.TotalEarned += tier.RewardAmount;
            account.LastCreditedAt = DateTime.UtcNow;
            account.UpdatedAt = DateTime.UtcNow;
            await _accountRepository.UpdateAsync(account);

            var getUpdatedTracking = await _trackingRepository.GetByIdAsync(tracking.Id);
            if (getUpdatedTracking == null || getUpdatedTracking.Status != ReferralTransactionStatus.Pending)
            {
                return;
            }
            getUpdatedTracking.Status = ReferralTransactionStatus.Credited;
            getUpdatedTracking.BonusCreditedAt = DateTime.UtcNow;
            getUpdatedTracking.UpdatedAt = DateTime.UtcNow;
            await _trackingRepository.UpdateAsync(tracking);
            _logger.LogInfo("Referrer {ReferrerId}: account activation bonus of NGN {Amount} credited for referring User {RefereeId}", tracking.UserId, tracking.BonusAmountEarned, tracking.ReferThisUser);
        }
        catch (Exception ex)
        {
            tracking.Status = ReferralTransactionStatus.Failed;
            tracking.Notes = $"Processing failed: {ex.Message}";
            tracking.UpdatedAt = DateTime.UtcNow;
            await _trackingRepository.UpdateAsync(tracking);
            _logger.LogError("Failed to process activation bonus for referral trackingId {TrackingId}", ex, tracking.Id);
        }
    }
    
    public async Task CreditSubscriptionBonusAsync(Guid referrerId, Guid refereeId, string referralCode, ServiceType serviceType, Guid subscriptionId)
    {
        //// Check if subscription bonus already credited
        //if (await _trackingRepository.IsSubscriptionBonusCreditedAsync(subscriptionId))
        //{
        //    _logger.LogWarning("Subscription bonus already credited for subscription {SubscriptionId}", subscriptionId);
        //    return;
        //}

        //// Get reward tier
        //var tier = await _tierRepository.GetByServiceTypeAsync(serviceType);
        //if (tier == null || !tier.IsActive || tier.RewardAmount <= 0)
        //{
        //    _logger.LogWarning("Reward tier not found or inactive for service type {ServiceType}", serviceType);
        //    return;
        //}

        //// Create tracking record
        //var tracking = new ReferralTracking
        //{
        //    Id = UUID.CreateVersion7(),
        //    UserId = referrerId,
        //    ReferralCode = referralCode,
        //    ReferThisUser = refereeId,
        //    ReferralBonusType = ReferralBonusType.SubscriptionBonus,
        //    ServiceType = serviceType,
        //    SubscriptionId = subscriptionId,
        //    BonusAmountEarned = tier.RewardAmount,
        //    Status = ReferralTransactionStatus.Pending,
        //    CreatedAt = DateTime.UtcNow
        //};

        //await _trackingRepository.CreateAsync(tracking);

        //// Update referrer account
        //var account = await GetOrCreateAccountAsync(referrerId);
        //account.PendingBalance += tier.RewardAmount;
        //account.ActiveReferrals = await _trackingRepository.GetActiveReferralsCountAsync(referrerId);
        //account.UpdatedAt = DateTime.UtcNow;
        //await _accountRepository.UpdateAsync(account);

        //_logger.LogInfo("Created {ServiceType} subscription bonus of {Amount} NGN for referrer {ReferrerId} from referee {RefereeId}",
        //    serviceType, tier.RewardAmount, referrerId, refereeId);

        //// Process immediately
        //await ProcessBonusTransactionAsync(tracking.Id);
    }

    #endregion

    #region Account Management
    public async Task<ReferralAccount?> GetReferralAccountAsync(Guid userId)
    {
        return await _accountRepository.GetByUserIdAsync(userId);
    }

    public async Task<ReferralAccount> GetOrCreateReferralAccountAsync(Guid userId)
    {
        var account = await _accountRepository.GetByUserIdAsync(userId);
        if (account == null)
        {
            account = new ReferralAccount
            {
                Id = UUID.CreateVersion7(),
                UserId = userId,
                PendingBalance = 0,
                AvailableBalance = 0,
                TotalEarned = 0,
                TotalWithdrawn = 0,
                TotalReferrals = 0,
                ActiveReferrals = 0,
                CreatedAt = DateTime.UtcNow
            };
            await _accountRepository.CreateAsync(account);
        }
        return account;
    }

    #endregion

    #region Queries

    public async Task<IEnumerable<ReferralTracking>> GetUserBonusTransactionsAsync(Guid userId, int page = 1, int pageSize = 20)
    {
        return await _trackingRepository.GetByUserIdAsync(userId, page, pageSize);
    }

    public async Task<ReferralRewardTier?> GetRewardTierAsync(ServiceType serviceType)
    {
        return await _tierRepository.GetByServiceTypeAsync(serviceType);
    }

    public async Task<IEnumerable<ReferralRewardTier>> GetAllRewardTiersAsync()
    {
        return await _tierRepository.GetAllAsync();
    }

    #endregion

    #region Admin Operations

    public async Task<ReferralRewardTier> UpdateRewardTierAsync(Guid tierId, decimal? rewardAmount, ServiceType? serviceType, bool? isActive, string? description)
    {
        var tier = await _tierRepository.GetByIdAsync(tierId);
        if (tier == null)
        {
            throw new InvalidOperationException("Reward tier not found");
        }

        if (rewardAmount.HasValue) tier.RewardAmount = rewardAmount.Value;
        if (serviceType.HasValue) tier.ServiceType = serviceType.Value;
        if (isActive.HasValue) tier.IsActive = isActive.Value;
        if (description != null) tier.Description = description;

        tier.UpdatedAt = DateTime.UtcNow;
        await _tierRepository.UpdateAsync(tier);
        _logger.LogInfo("Updated reward tier {TierId}: Amount={Amount}, IsActive={IsActive}", tierId, tier.RewardAmount, tier.IsActive);
        return tier;
    }

    //public async Task<ReferralTracking> ManualCreditBonusAsync(Guid userId, decimal amount, string notes)
    //{
    //    var account = await GetOrCreateReferralAccountAsync(userId);

    //    var tracking = new ReferralTracking
    //    {
    //        Id = UUID.CreateVersion7(),
    //        UserId = userId,
    //        ReferralCode = "MANUAL",
    //        ReferThisUser = Guid.Empty,
    //        ReferralBonusType = ReferralBonusType.ManualCredit,
    //        BonusAmountEarned = amount,
    //        Status = ReferralTransactionStatus.Pending,
    //        Notes = notes,
    //        CreatedAt = DateTime.UtcNow
    //    };

    //    await _trackingRepository.CreateAsync(tracking);

    //    account.PendingBalance += amount;
    //    account.UpdatedAt = DateTime.UtcNow;
    //    await _accountRepository.UpdateAsync(account);

    //    _logger.LogInfo("Manual credit of {Amount} NGN to user {UserId}: {Notes}", amount, userId, notes);

    //    // Process immediately
    //    await ProcessBonusTransactionAsync(tracking.Id);

    //    return tracking;
    //}

    //public async Task ProcessPendingTransactionsAsync()
    //{
    //    var pendingTransactions = await _trackingRepository.GetPendingTransactionsAsync();
    //    foreach (var tracking in pendingTransactions)
    //    {
    //        await ProcessBonusTransactionAsync(tracking.Id);
    //    }
    //}

    //private async Task ProcessBonusTransactionAsync(Guid trackingId)
    //{
    //    var tracking = await _trackingRepository.GetByIdAsync(trackingId);
    //    if (tracking == null || tracking.Status != ReferralTransactionStatus.Pending)
    //    {
    //        return;
    //    }

    //    try
    //    {
    //        var account = await GetOrCreateReferralAccountAsync(tracking.UserId);
    //        account.PendingBalance -= tracking.BonusAmountEarned;
    //        account.AvailableBalance += tracking.BonusAmountEarned;
    //        account.TotalEarned += tracking.BonusAmountEarned;
    //        account.LastCreditedAt = DateTime.UtcNow;
    //        account.UpdatedAt = DateTime.UtcNow;
    //        await _accountRepository.UpdateAsync(account);

    //        tracking.Status = ReferralTransactionStatus.Credited;
    //        tracking.BonusCreditedAt = DateTime.UtcNow;
    //        tracking.UpdatedAt = DateTime.UtcNow;
    //        await _trackingRepository.UpdateAsync(tracking);

    //        _logger.LogInfo("Processed bonus for referral trackingId {TrackingId}: {Amount} NGN credited to user {UserId}", trackingId, tracking.BonusAmountEarned, tracking.UserId);
    //    }
    //    catch (Exception ex)
    //    {
    //        tracking.Status = ReferralTransactionStatus.Failed;
    //        tracking.Notes = $"Processing failed: {ex.Message}";
    //        tracking.UpdatedAt = DateTime.UtcNow;
    //        await _trackingRepository.UpdateAsync(tracking);

    //        _logger.LogError("Failed to process bonus for referral trackingId {TrackingId}", ex, trackingId);
    //    }
    //}
    #endregion
}
