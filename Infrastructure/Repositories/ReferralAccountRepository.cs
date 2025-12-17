using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Repository for ReferralAccount entity
/// REFACTORED: Now uses 2-parameter pattern (no separate ReferralAccountDB model)
/// </summary>
public class ReferralAccountRepository : RepositoryCrud<ReferralAccount, Guid>, IReferralAccountRepository
{
    public ReferralAccountRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<ReferralAccount?> GetByUserIdAsync(Guid userId)
    {
        // REFACTORED: No mapping needed - working directly with ReferralAccount entity
        return await _dbSet.FirstOrDefaultAsync(a => a.UserId == userId);
    }

    public async Task UpdateBalancesAsync(Guid userId, decimal pendingDelta, decimal availableDelta, decimal earnedDelta)
    {
        // REFACTORED: Direct entity update
        var account = await _dbSet.FirstOrDefaultAsync(a => a.UserId == userId);

        if (account == null)
            throw new InvalidOperationException($"Referral account not found for user {userId}");

        account.PendingBalance += pendingDelta;
        account.AvailableBalance += availableDelta;
        account.TotalEarned += earnedDelta;
        account.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
    }
}
