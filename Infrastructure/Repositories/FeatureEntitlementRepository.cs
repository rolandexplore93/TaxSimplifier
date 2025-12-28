using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class FeatureEntitlementRepository : RepositoryCrud<FeatureEntitlement, Guid>, IFeatureEntitlementRepository
{
    public FeatureEntitlementRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<IEnumerable<FeatureEntitlement>> GetBySubscriptionIdAsync(Guid subscriptionId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.SubscriptionId == subscriptionId)
            .ToListAsync();
    }

    public async Task<FeatureEntitlement?> GetBySubscriptionAndFeatureAsync(Guid subscriptionId, FeatureKey featureKey)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.SubscriptionId == subscriptionId && x.FeatureKey == featureKey);
    }
}
