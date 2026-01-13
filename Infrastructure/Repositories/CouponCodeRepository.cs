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
        return await _dbSet.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Code == code, cancellationToken);
    }

    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _dbSet.AsNoTracking()
            .AnyAsync(c => c.Code == code, cancellationToken);
    }
}
