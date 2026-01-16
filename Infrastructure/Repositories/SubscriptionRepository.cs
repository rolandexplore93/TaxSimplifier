using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Domain.Helpers;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class SubscriptionRepository : RepositoryCrud<Subscription, Guid>, ISubscriptionRepository
{
    public SubscriptionRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<Subscription?> GetActiveSubscriptionByUserIdAndTaxYearAsync(Guid userId, int taxYear)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.UserId == userId &&
                x.TaxYear == taxYear &&
                (x.SubscriptionStatus == SubscriptionStatus.Active || x.SubscriptionStatus == SubscriptionStatus.FreeTrial));
    }

    public async Task<IEnumerable<Subscription>> GetUserSubscriptionsAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Subscription>> GetByUserIdAndYearAsync(Guid userId, int year)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.TaxYear == year)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Subscription>> GetActiveSubscriptionsByUserIdAndTaxYearAsync(Guid userId, int year)
    {
        return await _dbSet.AsNoTracking()
            .Where(x => x.UserId == userId && x.TaxYear == year && (x.SubscriptionStatus == SubscriptionStatus.Active || x.SubscriptionStatus == SubscriptionStatus.FreeTrial))
            .OrderBy(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<bool> HasActiveIndividualSubscriptionAsync(Guid userId, int taxYear)
    {
        return await _dbSet.AsNoTracking()
            .AnyAsync(x => x.UserId == userId && x.TaxYear == taxYear && x.PlanType == PlanType.FreeTrial == false && x.PlanType == PlanType.PayOnce == false 
                && x.ServiceType == ServiceType.TaxReturns && x.FMTClassId != Guid.Empty 
                && (x.SubscriptionStatus == SubscriptionStatus.Active || x.SubscriptionStatus == SubscriptionStatus.FreeTrial));
    }

    public async Task<Subscription?> GetActiveSubscriptionByUserIdYearAndTinAsync(Guid userId, int taxYear, string tin)
    {
        // Find subscription joined with TaxFilingCase by subscription id and matching TIN
        return await _dbContext.Set<Subscription>()
            .AsNoTracking()
            .Join(_dbContext.Set<TaxFilingCase>(), s => s.Id, t => t.SubscriptionId, (s, t) => new { s, t })
            .Where(x => x.s.UserId == userId && x.s.TaxYear == taxYear && x.t.TIN == tin && (x.s.SubscriptionStatus == SubscriptionStatus.Active || x.s.SubscriptionStatus == SubscriptionStatus.FreeTrial))
            .Select(x => x.s)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> HasActiveSubscriptionInSameGroupAsync(Guid userId, int taxYear, int packageKey)
    {
        var group = DomainUtil.GetTaxCategoryGroup(packageKey);

        var subscriptions = await _dbContext.Set<Subscription>().AsNoTracking().Where(x => x.UserId == userId && x.TaxYear == taxYear).ToListAsync();
        foreach (var sub in subscriptions)
        {
            var fmt = await _dbContext.Set<FMTClass>().FindAsync(sub.FMTClassId);
            if (fmt == null) continue;
            if (DomainUtil.GetTaxCategoryGroup((int)fmt.TaxReturnsPackageKey) == group)
                return true;
        }

        return false;
    }
}
