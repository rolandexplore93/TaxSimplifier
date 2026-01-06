using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class TaxFilingCaseRepository : RepositoryCrud<TaxFilingCase, Guid>, ITaxFilingCaseRepository
{
    public TaxFilingCaseRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<TaxFilingCase?> GetBySubscriptionIdAsync(Guid subscriptionId)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.SubscriptionId == subscriptionId);
    }

    public async Task<TaxFilingCase?> GetByInternalReferenceNoAsync(string internalReferenceNo)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.InternalReferenceNo == internalReferenceNo);
    }

    public async Task<int> GetNextSequentialNumberForTaxYearAsync(int taxYear)
    {
        var lastCase = await _dbSet
            .AsNoTracking()
            .Where(x => x.TaxYear == taxYear)
            .OrderByDescending(x => x.InternalReferenceNo)
            .FirstOrDefaultAsync();

        if (lastCase == null)
            return 1;

        var lastNumber = lastCase.InternalReferenceNo.Split('-').Last();
        return int.TryParse(lastNumber, out var number) ? number + 1 : 1;
    }

    public async Task<IEnumerable<TaxFilingCase>> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }
}
