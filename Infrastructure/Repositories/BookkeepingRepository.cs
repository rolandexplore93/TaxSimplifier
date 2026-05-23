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

    public async Task<IEnumerable<Bookkeeping>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.ToList();
        return await _dbSet
            .Where(x => idList.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Bookkeeping>> GetByTypeAsync(Guid taxFilingCaseId, BookkeepingType type)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.TaxFilingCaseId == taxFilingCaseId && x.BookkeepingType == type)
            .OrderByDescending(x => x.TransactionDate)
            .ToListAsync();
    }

    public async Task<BookkeepingCounts> GetBookkeepingCountsAsync(Guid taxFilingCaseId)
    {
        var counts = await _dbSet
            .AsNoTracking()
            .Where(x => x.TaxFilingCaseId == taxFilingCaseId)
            .GroupBy(_ => 1)
            .Select(g => new BookkeepingCounts(
                g.Count(),
                g.Count(x => x.EntryMethod == EntryMethod.AIAssisted)))
            .FirstOrDefaultAsync();

        return counts ?? new BookkeepingCounts(0, 0);
    }

    public async Task<(IEnumerable<Bookkeeping> items, int totalCount)> GetVatRecordsAsync(
        Guid taxFilingCaseId,
        int month,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .AsNoTracking()
            .Where(x => x.TaxFilingCaseId == taxFilingCaseId
                     && x.TransactionDate.Month == month
                     && x.VATAmountNaira != 0);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.TransactionDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IEnumerable<VatMonthTotals>> GetVatYearTotalsAsync(
        Guid taxFilingCaseId,
        int taxYear,
        CancellationToken cancellationToken = default)
    {
        var results = await _dbSet
            .AsNoTracking()
            .Where(x => x.TaxFilingCaseId == taxFilingCaseId
                     && x.TransactionDate.Year == taxYear
                     && x.VATAmountNaira != 0)
            .GroupBy(x => x.TransactionDate.Month)
            .Select(g => new
            {
                Month     = g.Key,
                OutputVat = g.Where(x => x.BookkeepingType == BookkeepingType.Inflow)
                             .Sum(x => (decimal?)(x.VATAmountNaira)) ?? 0m,
                InputVat  = g.Where(x => x.BookkeepingType == BookkeepingType.Expense)
                             .Sum(x => (decimal?)(x.VATAmountNaira)) ?? 0m
            })
            .ToListAsync(cancellationToken);

        return results.Select(x => new VatMonthTotals(x.Month, x.OutputVat, x.InputVat, x.OutputVat - x.InputVat));
    }
}
