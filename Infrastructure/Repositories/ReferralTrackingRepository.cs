using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Repository for ReferralTracking entity
/// REFACTORED: Now uses 2-parameter pattern (no separate ReferralTrackingDB model)
/// </summary>
public class ReferralTrackingRepository : RepositoryCrud<ReferralTracking, Guid>, IReferralTrackingRepository
{
    public ReferralTrackingRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<ReferralTracking?> GetByRefereeIdAsync(Guid refereeId)
    {
        return await _dbSet.FirstOrDefaultAsync(rt => rt.RefereeId == refereeId);
    }

    public async Task<IEnumerable<ReferralTracking>> GetByReferrerIdAsync(Guid referrerId)
    {
        return await _dbSet
            .Where(rt => rt.ReferrerId == referrerId)
            .OrderByDescending(rt => rt.CreatedAt)
            .ToListAsync();
    }

    public async Task<bool> IsUserReferredAsync(Guid userId)
    {
        return await _dbSet.AnyAsync(rt => rt.RefereeId == userId);
    }
}
