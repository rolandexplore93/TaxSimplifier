using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Repository for ReferralTransaction entity
/// REFACTORED: Now uses 2-parameter pattern (no separate ReferralTransactionDB model)
/// </summary>
public class ReferralTransactionRepository : RepositoryCrud<ReferralTransaction, Guid>, IReferralTransactionRepository
{
    public ReferralTransactionRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<ReferralTransaction>> GetByReferrerIdAsync(Guid referrerId, int page = 1, int pageSize = 20)
    {
        // REFACTORED: No mapping needed - working directly with ReferralTransaction entity
        return await _dbSet
            .Where(t => t.ReferrerId == referrerId)
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<ReferralTransaction>> GetPendingTransactionsAsync()
    {
        return await _dbSet
            .Where(t => t.Status == ReferralTransactionStatus.Pending)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync();
    }

    public async Task<bool> IsSubscriptionCreditedAsync(Guid subscriptionId)
    {
        return await _dbSet
            .AnyAsync(t => t.SubscriptionId == subscriptionId &&
                t.TransactionType == ReferralTransactionType.SubscriptionBonus);
    }

    public async Task<IEnumerable<ReferralTransaction>> GetByTrackingIdAsync(Guid trackingId)
    {
        return await _dbSet
            .Where(t => t.ReferralTrackingId == trackingId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }
}
