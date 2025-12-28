using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class BookkeepingRepository : RepositoryCrud<Bookkeeping, Guid>, IBookkeepingRepository
{
    public BookkeepingRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<IEnumerable<Bookkeeping>> GetByTaxFilingCaseIdAsync(Guid taxFilingCaseId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.TaxFilingCaseId == taxFilingCaseId)
            .OrderByDescending(x => x.TransactionDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<Bookkeeping>> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.TransactionDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<Bookkeeping>> GetByTypeAsync(Guid taxFilingCaseId, BookkeepingType type)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.TaxFilingCaseId == taxFilingCaseId && x.BookkeepingType == type)
            .OrderByDescending(x => x.TransactionDate)
            .ToListAsync();
    }

    public async Task<int> GetRecordCountByTaxFilingCaseAsync(Guid taxFilingCaseId, BookkeepingType type)
    {
        return await _dbSet
        .AsNoTracking()
        .CountAsync(x => x.TaxFilingCaseId == taxFilingCaseId && x.BookkeepingType == type);
    }
}
