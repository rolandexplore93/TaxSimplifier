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
}
