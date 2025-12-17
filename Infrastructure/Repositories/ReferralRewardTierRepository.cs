using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Repository for ReferralRewardTier entity
/// REFACTORED: Now uses 2-parameter pattern (no separate ReferralRewardTierDB model)
/// </summary>
public class ReferralRewardTierRepository : RepositoryCrud<ReferralRewardTier, Guid>, IReferralRewardTierRepository
{
    public ReferralRewardTierRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<ReferralRewardTier?> GetByServiceTypeAsync(ServiceType serviceType)
    {
        return await _dbSet.FirstOrDefaultAsync(t => t.ServiceType == serviceType && t.IsActive);
    }

    public async Task<IEnumerable<ReferralRewardTier>> GetActiveTiersAsync()
    {
        return await _dbSet.Where(t => t.IsActive).ToListAsync();
    }
}
