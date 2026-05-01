using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class VATRemittanceRepository : RepositoryCrud<VATRemittance, Guid>, IVATRemittanceRepository
{
    public VATRemittanceRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<IEnumerable<VATRemittance>> GetByTaxFilingCaseAndYearAsync(Guid taxFilingCaseId, int taxYear, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.TaxFilingCaseId == taxFilingCaseId && x.TaxYear == taxYear)
            .OrderBy(x => x.VatMonth)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<VATRemittance>> GetByTaxFilingCaseAsync(Guid taxFilingCaseId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.TaxFilingCaseId == taxFilingCaseId)
            .OrderBy(x => x.TaxYear)
            .ThenBy(x => x.VatMonth)
            .ToListAsync(cancellationToken);
    }

    public async Task<VATRemittance?> GetByMonthAsync(Guid taxFilingCaseId, int taxYear, int vatMonth, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.TaxFilingCaseId == taxFilingCaseId
                     && x.TaxYear == taxYear
                     && x.VatMonth == vatMonth,
                cancellationToken);
    }

    public async Task<bool> ExistsForYearAsync(Guid taxFilingCaseId, int taxYear, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AnyAsync(x => x.TaxFilingCaseId == taxFilingCaseId && x.TaxYear == taxYear, cancellationToken);
    }
}
