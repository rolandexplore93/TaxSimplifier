using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class BankStatementRepository : RepositoryCrud<BankStatement, Guid>, IBankStatementRepository
{
    public BankStatementRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<IEnumerable<BankStatement>> GetByTaxFilingCaseIdAsync(Guid taxFilingCaseId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.TaxFilingCaseId == taxFilingCaseId)
            .OrderByDescending(x => x.Year)
            .ThenByDescending(x => x.Month)
            .ToListAsync();
    }

    public async Task<IEnumerable<BankStatement>> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.Year)
            .ThenByDescending(x => x.Month)
            .ToListAsync();
    }

    public async Task<BankStatement?> GetByTaxFilingCaseAndMonthYearAsync(Guid taxFilingCaseId, string month, int year)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TaxFilingCaseId == taxFilingCaseId
                && x.Month == month
                && x.Year == year);
    }

    public async Task<IEnumerable<BankStatement>> GetAllByTaxFilingCaseAndMonthYearAsync(Guid taxFilingCaseId, string month, int year)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.TaxFilingCaseId == taxFilingCaseId
                && x.Month == month
                && x.Year == year)
            .OrderBy(x => x.BankName)
            .ThenBy(x => x.AccountNumber)
            .ToListAsync();
    }

    public async Task<BankStatement?> GetByTaxFilingCaseAccountAndMonthYearAsync(Guid taxFilingCaseId, string accountNumber, string month, int year)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TaxFilingCaseId == taxFilingCaseId
                && x.AccountNumber == accountNumber
                && x.Month == month
                && x.Year == year);
    }

    public async Task<BankStatement?> GetByTaxFilingCaseBankAccountAndMonthYearAsync(Guid taxFilingCaseId, string bankName, string accountNumber, string month, int year)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TaxFilingCaseId == taxFilingCaseId
                && x.BankName == bankName
                && x.AccountNumber == accountNumber
                && x.Month == month
                && x.Year == year);
    }

    public async Task<IEnumerable<BankStatement>> GetUnreconciledStatementsAsync(Guid taxFilingCaseId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.TaxFilingCaseId == taxFilingCaseId
                && (!x.IsReconciled.HasValue || x.IsReconciled == false))
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ToListAsync();
    }

    public async Task<int> GetStatementCountByTaxFilingCaseAsync(Guid taxFilingCaseId)
    {
        return await _dbSet
            .AsNoTracking()
            .CountAsync(x => x.TaxFilingCaseId == taxFilingCaseId);
    }
}
