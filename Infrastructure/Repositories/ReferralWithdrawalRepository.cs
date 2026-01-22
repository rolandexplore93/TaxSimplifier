using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ReferralWithdrawalRepository : RepositoryCrud<ReferralWithdrawal, Guid>, IReferralWithdrawalRepository
{
    public ReferralWithdrawalRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<IEnumerable<ReferralWithdrawal>> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(x => x.BankAccount)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.RequestedAt)
            .ToListAsync();
    }

    public async Task<int> GetTodayWithdrawalCountAsync(Guid userId)
    {
        var todayStart = DateTime.UtcNow.Date;
        var todayEnd = todayStart.AddDays(1);

        return await _dbSet
            .AsNoTracking()
            .CountAsync(x => 
                x.UserId == userId && 
                x.RequestedAt >= todayStart && 
                x.RequestedAt < todayEnd &&
                x.Status != WithdrawalStatus.Rejected);
    }

    public async Task<IEnumerable<ReferralWithdrawal>> GetPendingWithdrawalsAsync()
    {
        return await _dbSet
            .AsNoTracking()
            .Include(x => x.BankAccount)
            .Where(x => x.Status == WithdrawalStatus.Pending)
            .OrderBy(x => x.RequestedAt)
            .ToListAsync();
    }

    public async Task<ReferralWithdrawal?> GetByReferenceNumberAsync(string referenceNumber)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(x => x.BankAccount)
            .FirstOrDefaultAsync(x => x.ReferenceNumber == referenceNumber);
    }
}
