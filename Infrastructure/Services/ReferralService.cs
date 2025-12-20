using Application.Common.Logging;
using Application.Interfaces;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using System.Text;

namespace Infrastructure.Services;

/// <summary>
/// Implements referral system business logic using Repository pattern
/// </summary>
public class ReferralService : IReferralService
{
    private readonly IReferralCodeRepository _codeRepository;
    private readonly IReferralRewardTierRepository _tierRepository;
    private readonly IReferralTrackingRepository _trackingRepository;
    private readonly IReferralTransactionRepository _transactionRepository;
    private readonly IReferralAccountRepository _accountRepository;
    private readonly ILoggerManager _logger;
    private static readonly char[] _codeCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789".ToCharArray();

    public ReferralService(
        IReferralCodeRepository codeRepository,
        IReferralRewardTierRepository tierRepository,
        IReferralTrackingRepository trackingRepository,
        IReferralTransactionRepository transactionRepository,
        IReferralAccountRepository accountRepository,
        ILoggerManager logger)
    {
        _codeRepository = codeRepository;
        _tierRepository = tierRepository;
        _trackingRepository = trackingRepository;
        _transactionRepository = transactionRepository;
        _accountRepository = accountRepository;
        _logger = logger;
    }

    #region Referral Code Management

    public async Task<ReferralCode> GenerateReferralCodeAsync(Guid userId)
    {
        // Check if user already has a code
        var existingCode = await _codeRepository.GetByUserIdAsync(userId);
        if (existingCode != null)
        {
            throw new InvalidOperationException("User already has a referral code");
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
                throw new InvalidOperationException("Failed to generate unique referral code after multiple attempts");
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

        _logger.LogInfo("Generated referral code {Code} for user {UserId}", code, userId);

        return referralCode;
    }

    public async Task<ReferralCode?> GetUserReferralCodeAsync(Guid userId)
    {
        return await _codeRepository.GetByUserIdAsync(userId);
    }

    public async Task<ReferralCode?> ValidateReferralCodeAsync(string code)
    {
        return await _codeRepository.GetByCodeAsync(code);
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

    #region Referral Tracking

    public async Task<ReferralTracking> TrackReferralAsync(Guid referralCodeId, Guid referrerId, Guid refereeId, string referralCode)
    {
        // Check if referee is already tracked
        var existingTracking = await _trackingRepository.GetByRefereeIdAsync(refereeId);
        if (existingTracking != null)
        {
            throw new InvalidOperationException($"User {refereeId} has already been referred by another user");
        }

        // Prevent self-referral
        if (referrerId == refereeId)
        {
            throw new InvalidOperationException("Users cannot refer themselves");
        }

        var tracking = new ReferralTracking
        {
            Id = UUID.CreateVersion7(),
            ReferralCodeId = referralCodeId,
            ReferrerId = referrerId,
            RefereeId = refereeId,
            ReferralCode = referralCode,
            CreatedAt = DateTime.UtcNow,
            ActivationBonusCredited = false,
            TotalBonusEarned = 0,
            TotalSubscriptionCount = 0
        };

        await _trackingRepository.CreateAsync(tracking);

        // Update referral code usage
        var codeEntity = await _codeRepository.GetByIdAsync(referralCodeId);
        if (codeEntity != null)
        {
            codeEntity.TimesUsed++;
            await _codeRepository.UpdateAsync(codeEntity);
        }

        // Update referrer's total referrals count
        var referrerAccount = await GetOrCreateAccountAsync(referrerId);
        referrerAccount.TotalReferrals++;
        referrerAccount.UpdatedAt = DateTime.UtcNow;
        await _accountRepository.UpdateAsync(referrerAccount);

        _logger.LogInfo("Tracked referral: {ReferrerId} referred {RefereeId} with code {Code}",
            referrerId, refereeId, referralCode);

        return tracking;
    }

    public async Task CreditActivationBonusAsync(Guid refereeId)
    {
        var tracking = await _trackingRepository.GetByRefereeIdAsync(refereeId);
        if (tracking == null)
        {
            _logger.LogWarning("No referral tracking found for referee {RefereeId}", refereeId);
            return;
        }

        if (tracking.ActivationBonusCredited)
        {
            _logger.LogWarning("Activation bonus already credited to the referrer of referee {RefereeId}", refereeId);
            return;
        }

        // Get activation reward tier
        var tier = await _tierRepository.GetByServiceTypeAsync(ServiceType.Activation);
        if (tier == null || !tier.IsActive || tier.RewardAmount <= 0)
        {
            _logger.LogInfo("Activation bonus not configured or inactive");
            return;
        }

        // Mark activation milestone
        tracking.AccountActivatedAt = DateTime.UtcNow;
        tracking.ActivationBonusCredited = true;
        tracking.ActivationBonusAmount = tier.RewardAmount;
        tracking.ActivationBonusCreditedAt = DateTime.UtcNow;
        tracking.TotalBonusEarned += tier.RewardAmount;
        tracking.UpdatedAt = DateTime.UtcNow;
        await _trackingRepository.UpdateAsync(tracking);

        // Create transaction
        var transaction = new ReferralTransaction
        {
            Id = UUID.CreateVersion7(),
            ReferralTrackingId = tracking.Id,
            ReferrerId = tracking.ReferrerId,
            RefereeId = tracking.RefereeId,
            TransactionType = ReferralTransactionType.ActivationBonus,
            ServiceType = ServiceType.Activation,
            Amount = tier.RewardAmount,
            Status = ReferralTransactionStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        await _transactionRepository.CreateAsync(transaction);

        // Update referrer account pending balance
        var account = await GetOrCreateAccountAsync(tracking.ReferrerId);
        account.PendingBalance += tier.RewardAmount;
        account.UpdatedAt = DateTime.UtcNow;
        await _accountRepository.UpdateAsync(account);

        _logger.LogInfo("Credited activation bonus of {Amount} NGN to the referrer of referee {RefereeId}",
            tier.RewardAmount, tracking.ReferrerId, refereeId);

        // Process pending transaction immediately
        await ProcessTransactionAsync(transaction.Id);
    }

    public async Task CreditSubscriptionBonusAsync(Guid refereeId, ServiceType serviceType, Guid subscriptionId)
    {
        var tracking = await _trackingRepository.GetByRefereeIdAsync(refereeId);
        if (tracking == null)
        {
            _logger.LogWarning("No referral tracking found for referee {RefereeId}", refereeId);
            return;
        }

        // Get reward tier
        var tier = await _tierRepository.GetByServiceTypeAsync(serviceType);
        if (tier == null || !tier.IsActive || tier.RewardAmount <= 0)
        {
            _logger.LogWarning("Reward tier not found or inactive for service type {ServiceType}", serviceType);
            return;
        }

        // Check if already credited
        if (await _transactionRepository.IsSubscriptionCreditedAsync(subscriptionId))
        {
            _logger.LogWarning("Subscription bonus already credited for subscription {SubscriptionId}", subscriptionId);
            return;
        }

        // Update first subscription milestone
        if (!tracking.FirstSubscriptionAt.HasValue)
        {
            tracking.FirstSubscriptionAt = DateTime.UtcNow;
            var account = await GetOrCreateAccountAsync(tracking.ReferrerId);
            account.ActiveReferrals++;
            await _accountRepository.UpdateAsync(account);
        }

        // Update tracking
        tracking.TotalBonusEarned += tier.RewardAmount;
        tracking.TotalSubscriptionCount++;
        tracking.UpdatedAt = DateTime.UtcNow;
        await _trackingRepository.UpdateAsync(tracking);

        // Create transaction
        var transaction = new ReferralTransaction
        {
            Id = UUID.CreateVersion7(),
            ReferralTrackingId = tracking.Id,
            ReferrerId = tracking.ReferrerId,
            RefereeId = tracking.RefereeId,
            TransactionType = ReferralTransactionType.SubscriptionBonus,
            ServiceType = serviceType,
            SubscriptionId = subscriptionId,
            Amount = tier.RewardAmount,
            Status = ReferralTransactionStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        await _transactionRepository.CreateAsync(transaction);

        // Update referrer account
        var referrerAccount = await GetOrCreateAccountAsync(tracking.ReferrerId);
        referrerAccount.PendingBalance += tier.RewardAmount;
        referrerAccount.UpdatedAt = DateTime.UtcNow;
        await _accountRepository.UpdateAsync(referrerAccount);

        _logger.LogInfo("Credited {ServiceType} bonus of {Amount} NGN to {ReferrerId} for referee {RefereeId}",
            serviceType, tier.RewardAmount, tracking.ReferrerId, refereeId);

        // Process immediately
        await ProcessTransactionAsync(transaction.Id);
    }

    #endregion

    #region Account Management

    public async Task<ReferralAccount> GetOrCreateReferralAccountAsync(Guid userId)
    {
        return await GetOrCreateAccountAsync(userId);
    }

    public async Task<ReferralAccount?> GetReferralAccountAsync(Guid userId)
    {
        return await _accountRepository.GetByUserIdAsync(userId);
    }

    private async Task<ReferralAccount> GetOrCreateAccountAsync(Guid userId)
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

    public async Task<IEnumerable<ReferralTracking>> GetUserReferralsAsync(Guid userId)
    {
        return await _trackingRepository.GetByReferrerIdAsync(userId);
    }

    public async Task<IEnumerable<ReferralTransaction>> GetUserTransactionsAsync(Guid userId, int page = 1, int pageSize = 20)
    {
        return await _transactionRepository.GetByReferrerIdAsync(userId, page, pageSize);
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

    public async Task<ReferralRewardTier> UpdateRewardTierAsync(Guid tierId, decimal newAmount, bool isActive)
    {
        var tier = await _tierRepository.GetByIdAsync(tierId);
        if (tier == null)
        {
            throw new InvalidOperationException("Reward tier not found");
        }

        tier.RewardAmount = newAmount;
        tier.IsActive = isActive;
        tier.UpdatedAt = DateTime.UtcNow;
        await _tierRepository.UpdateAsync(tier);

        _logger.LogInfo("Updated reward tier {TierId}: Amount={Amount}, IsActive={IsActive}",
            tierId, newAmount, isActive);

        return tier;
    }

    public async Task<ReferralTransaction> ManualCreditBonusAsync(Guid userId, decimal amount, string notes)
    {
        var account = await GetOrCreateAccountAsync(userId);

        var transaction = new ReferralTransaction
        {
            Id = UUID.CreateVersion7(),
            ReferralTrackingId = Guid.Empty, // No tracking for manual credits
            ReferrerId = userId,
            RefereeId = Guid.Empty,
            TransactionType = ReferralTransactionType.ManualCredit,
            Amount = amount,
            Status = ReferralTransactionStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            Notes = notes
        };

        await _transactionRepository.CreateAsync(transaction);

        account.PendingBalance += amount;
        account.UpdatedAt = DateTime.UtcNow;
        await _accountRepository.UpdateAsync(account);

        _logger.LogInfo("Manual credit of {Amount} NGN to user {UserId}: {Notes}", amount, userId, notes);

        // Process immediately
        await ProcessTransactionAsync(transaction.Id);

        return transaction;
    }

    public async Task ProcessPendingTransactionsAsync()
    {
        var pendingTransactions = await _transactionRepository.GetPendingTransactionsAsync();
        foreach (var transaction in pendingTransactions)
        {
            await ProcessTransactionAsync(transaction.Id);
        }
    }

    private async Task ProcessTransactionAsync(Guid transactionId)
    {
        var transaction = await _transactionRepository.GetByIdAsync(transactionId);
        if (transaction == null || transaction.Status != ReferralTransactionStatus.Pending)
        {
            return;
        }

        try
        {
            transaction.Status = ReferralTransactionStatus.Processing;
            await _transactionRepository.UpdateAsync(transaction);

            var account = await GetOrCreateAccountAsync(transaction.ReferrerId);

            // Move from pending to available
            account.PendingBalance -= transaction.Amount;
            account.AvailableBalance += transaction.Amount;
            account.TotalEarned += transaction.Amount;
            account.LastCreditedAt = DateTime.UtcNow;
            account.UpdatedAt = DateTime.UtcNow;
            await _accountRepository.UpdateAsync(account);

            transaction.Status = ReferralTransactionStatus.Credited;
            transaction.CreditedAt = DateTime.UtcNow;
            await _transactionRepository.UpdateAsync(transaction);

            _logger.LogInfo("Processed transaction {TransactionId}: {Amount} NGN credited to user {UserId}",
                transactionId, transaction.Amount, transaction.ReferrerId);
        }
        catch (Exception ex)
        {
            transaction.Status = ReferralTransactionStatus.Failed;
            transaction.Notes = $"Processing failed: {ex.Message}";
            await _transactionRepository.UpdateAsync(transaction);

            _logger.LogError("Failed to process transaction {TransactionId}", ex, transactionId);
        }
    }

    #endregion
}
