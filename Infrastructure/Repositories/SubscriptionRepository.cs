using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class SubscriptionRepository : RepositoryCrud<Subscription, Guid>, ISubscriptionRepository
{
    public SubscriptionRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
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

    public async Task<Subscription?> GetActiveSubscriptionByUserIdYearAndTinAsync(Guid userId, int taxYear, string tin)
    {
        // Find subscription joined with TaxFilingProfileData by TaxFilingCaseId and matching TIN
        return await _dbContext.Set<Subscription>()
            .AsNoTracking()
            .Join(_dbContext.Set<TaxFilingCase>(), s => s.Id, t => t.SubscriptionId, (s, t) => new { s, t })
            .Join(_dbContext.Set<TaxFilingProfileData>(), st => st.t.Id, p => p.TaxFilingCaseId, (st, p) => new { st.s, p })
            .Where(x => x.s.UserId == userId && x.s.TaxYear == taxYear && x.p.TIN == tin && (x.s.SubscriptionStatus == SubscriptionStatus.Active || x.s.SubscriptionStatus == SubscriptionStatus.FreeTrial))
            .Select(x => x.s)
            .FirstOrDefaultAsync();
    }
}
