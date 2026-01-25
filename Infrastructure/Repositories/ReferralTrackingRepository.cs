using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ReferralTrackingRepository : RepositoryCrud<ReferralTracking, Guid>, IReferralTrackingRepository
{
    private readonly ApplicationDbContext _context;

    public ReferralTrackingRepository(ApplicationDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ReferralTracking>> GetByUserIdAsync(Guid userId, int page = 1, int pageSize = 100)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(rt => rt.UserId == userId)
            .OrderByDescending(rt => rt.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<ReferralRecordInfo>> GetReferralRecordsWithUserInfoAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(rt => rt.UserId == userId)
            .Join(
                _context.Users,
                rt => rt.ReferThisUser,
                u => u.Id,
                (rt, u) => new ReferralRecordInfo
                {
                    RefereeId = rt.ReferThisUser,
                    RefereeName = $"{u.FirstName} {u.LastName}",
                    BonusType = rt.ReferralBonusType,
                    DateInitiated = rt.CreatedAt,
                    Status = rt.Status,
                    BonusAmountEarned = rt.BonusAmountEarned
                })
            .OrderByDescending(r => r.DateInitiated)
            .ToListAsync();
    }

    public async Task<bool> IsActivationBonusAlreadyCreditedAsync(Guid referrerId, Guid refereeId)
    {
        return await _dbSet
            .AsNoTracking()
            .AnyAsync(rt => 
                rt.UserId == referrerId && 
                rt.ReferThisUser == refereeId && 
                rt.ReferralBonusType == ReferralBonusType.AccountActivation &&
                rt.Status == ReferralTransactionStatus.Credited);
    }

    //public async Task<bool> IsSubscriptionBonusCreditedAsync(Guid subscriptionId)
    //{
    //    return await _dbSet
    //        .AsNoTracking()
    //        .AnyAsync(rt => 
    //            rt.SubscriptionId == subscriptionId && 
    //            rt.ReferralBonusType == ReferralBonusType.SubscriptionBonus);
    //}

    public async Task<IEnumerable<ReferralTracking>> GetPendingTransactionsAsync()
    {
        return await _dbSet
            .Where(rt => rt.Status == ReferralTransactionStatus.Pending)
            .OrderBy(rt => rt.CreatedAt)
            .ToListAsync();
    }

    public async Task<int> GetTotalReferralsCountAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(rt => rt.UserId == userId)
            .Select(rt => rt.ReferThisUser)
            .Distinct()
            .CountAsync();
    }

    public async Task<int> GetActiveReferralsCountAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(rt => rt.UserId == userId)
            .Select(rt => rt.ReferThisUser)
            .Distinct()
            .CountAsync();
    }
}
