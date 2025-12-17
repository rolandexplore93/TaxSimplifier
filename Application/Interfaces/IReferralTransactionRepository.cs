using Domain.Entities;

namespace Application.Interfaces;

public interface IReferralTransactionRepository : IRepositoryCrud<ReferralTransaction, Guid>
{
    /// <summary>
    /// Get all transactions for a user (referrer)
    /// </summary>
    Task<IEnumerable<ReferralTransaction>> GetByReferrerIdAsync(Guid referrerId, int page = 1, int pageSize = 20);

    /// <summary>
    /// Get pending transactions
    /// </summary>
    Task<IEnumerable<ReferralTransaction>> GetPendingTransactionsAsync();

    /// <summary>
    /// Check if subscription has already been credited
    /// </summary>
    Task<bool> IsSubscriptionCreditedAsync(Guid subscriptionId);

    /// <summary>
    /// Get transactions by tracking ID
    /// </summary>
    Task<IEnumerable<ReferralTransaction>> GetByTrackingIdAsync(Guid trackingId);
}
