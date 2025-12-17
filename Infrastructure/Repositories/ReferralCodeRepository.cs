using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Repository for ReferralCode entity
/// REFACTORED: Now uses 2-parameter pattern (no separate ReferralCodeDB model)
/// </summary>
public class ReferralCodeRepository : RepositoryCrud<ReferralCode, Guid>, IReferralCodeRepository
{
    public ReferralCodeRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<ReferralCode?> GetByCodeAsync(string code)
    {
        return await _dbSet.FirstOrDefaultAsync(rc => rc.Code == code);
    }

    public async Task<ReferralCode?> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet.FirstOrDefaultAsync(rc => rc.UserId == userId);
    }

    public async Task<bool> CodeExistsAsync(string code)
    {
        return await _dbSet.AnyAsync(rc => rc.Code == code);
    }
}
