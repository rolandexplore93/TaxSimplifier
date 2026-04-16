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

    public async Task<FeatureEntitlement?> GetByTaxFilingCaseAndFeatureTrackedAsync(Guid taxFilingCaseId, FeatureKey featureKey, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(x => x.TaxFilingCaseId == taxFilingCaseId && x.FeatureKey == featureKey, cancellationToken);
    }

    public async Task<IEnumerable<FeatureEntitlement>> GetByFeatureKeyAndPlanTypeTrackedAsync(FeatureKey featureKey, PlanType planType, CancellationToken cancellationToken = default)
    {
        var subscriptionIds = _dbContext.Set<Subscription>()
            .Where(s => s.PlanType == planType)
            .Select(s => s.Id);

        return await _dbSet
            .Where(e => e.FeatureKey == featureKey && subscriptionIds.Contains(e.SubscriptionId))
            .ToListAsync(cancellationToken);
    }
}
