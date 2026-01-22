using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class BankAccountRepository : RepositoryCrud<BankAccount, Guid>, IBankAccountRepository
{
    public BankAccountRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<IEnumerable<BankAccount>> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.UserId == userId && !x.IsDeleted)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<BankAccount?> FindExistingAccountAsync(Guid userId, string accountNumber, string bankName)
    {
        return await _dbSet
            .FirstOrDefaultAsync(x => 
                x.UserId == userId && 
                x.AccountNumber == accountNumber && 
                x.BankName == bankName &&
                !x.IsDeleted);
    }
}
