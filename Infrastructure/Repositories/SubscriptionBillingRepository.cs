using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class SubscriptionBillingRepository : RepositoryCrud<SubscriptionBilling, Guid>, ISubscriptionBillingRepository
{
    public SubscriptionBillingRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<SubscriptionBilling?> GetBySubscriptionIdAsync(Guid subscriptionId)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.SubscriptionId == subscriptionId);
    }

    public async Task<SubscriptionBilling?> GetNextDueBillingAsync(Guid subscriptionId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.SubscriptionId == subscriptionId &&
                         x.NextPaymentDueAt.HasValue &&
                         x.NextPaymentDueAt.Value > DateTime.UtcNow)
            .OrderBy(x => x.NextPaymentDueAt)
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<SubscriptionBilling>> GetUnpaidBillingsAsync(Guid subscriptionId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.SubscriptionId == subscriptionId && x.BalanceRemaining > 0)
            .ToListAsync();
    }
}
