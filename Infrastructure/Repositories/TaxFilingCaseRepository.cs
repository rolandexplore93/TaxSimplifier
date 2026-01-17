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

    public async Task<bool> HasTaxPlanForTinAsync(Guid userId, int taxYear, string tin)
    {
        return await _dbSet
            .AsNoTracking()
            .AnyAsync(x => x.UserId == userId && x.TaxYear == taxYear && x.TIN == tin);
    }

    public async Task<bool> HasTaxPlanInCategoryAsync(Guid userId, int taxYear, string categoryGroup)
    {
        // Join TaxFilingCase with FMTClass to check by package key range (category group)
        // Category groups based on DomainUtil.GetTaxCategoryGroup():
        // - PIT_INDIVIDUAL: 1000-1999
        // - PIT_BUSINESS: 2000-2999
        // - CIT_COMPANY: 3000-5999
        return await _dbContext.Set<TaxFilingCase>()
            .AsNoTracking()
            .Join(_dbContext.Set<FMTClass>(), t => t.FMTClassId, f => f.Id, (t, f) => new { t, f })
            .Where(x => x.t.UserId == userId && x.t.TaxYear == taxYear)
            .Where(x =>
                (categoryGroup == "PIT_INDIVIDUAL" && (int)x.f.TaxReturnsPackageKey >= 1000 && (int)x.f.TaxReturnsPackageKey < 2000) ||
                (categoryGroup == "PIT_BUSINESS" && (int)x.f.TaxReturnsPackageKey >= 2000 && (int)x.f.TaxReturnsPackageKey < 3000) ||
                (categoryGroup == "CIT_COMPANY" && (int)x.f.TaxReturnsPackageKey >= 3000 && (int)x.f.TaxReturnsPackageKey < 6000))
            .AnyAsync();
    }
}
