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
}
