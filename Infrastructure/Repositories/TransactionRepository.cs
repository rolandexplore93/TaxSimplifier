using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class TransactionRepository : RepositoryCrud<Transaction, Guid>, ITransactionRepository
{
    public TransactionRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<IEnumerable<Transaction>> GetByPaymentSessionIdAsync(Guid paymentSessionId)
    {
        return await _dbSet
            //.AsNoTracking()
            .Where(x => x.PaymentSessionId == paymentSessionId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<Transaction?> GetByProviderReferenceAsync(string providerReference)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ProviderReference == providerReference);
    }

    public async Task<IEnumerable<Transaction>> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.PaidAt ?? x.CreatedAt)
            .ToListAsync();
    }
}
