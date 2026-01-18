using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class CouponCodeRepository : RepositoryCrud<CouponCode, Guid>, ICouponCodeRepository
{
    public CouponCodeRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<CouponCode?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        // No AsNoTracking - coupon may be modified (CurrentUsageCount increment)
        return await _dbSet
            .FirstOrDefaultAsync(c => c.Code == code, cancellationToken);
    }

    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default)
    {
        // Read-only existence check
        return await _dbSet
            .AsNoTracking()
            .AnyAsync(c => c.Code == code, cancellationToken);
    }

    public async Task<bool> TryIncrementUsageAsync(string code, CancellationToken cancellationToken = default)
    {
        // Use raw SQL to perform an atomic conditional update to avoid race conditions.
        var sql = @"UPDATE CouponCodes
            SET CurrentUsageCount = CurrentUsageCount + 1
            WHERE Code = {0} AND (MaxUsage IS NULL OR CurrentUsageCount < MaxUsage)";

        var rows = await _dbContext.Database.ExecuteSqlInterpolatedAsync($"UPDATE CouponCodes SET CurrentUsageCount = CurrentUsageCount + 1 WHERE Code = {code} AND (MaxUsage IS NULL OR CurrentUsageCount < MaxUsage)", cancellationToken);
        return rows > 0;
    }
}
