using Domain.Entities;

namespace Application.Interfaces;

public interface IBankStatementRepository : IRepositoryCrud<BankStatement, Guid>
{
    Task<IEnumerable<BankStatement>> GetByTaxFilingCaseIdAsync(Guid taxFilingCaseId);
    Task<IEnumerable<BankStatement>> GetByUserIdAsync(Guid userId);
    Task<BankStatement?> GetByTaxFilingCaseAndMonthYearAsync(Guid taxFilingCaseId, int month, int year);
    Task<IEnumerable<BankStatement>> GetUnreconciledStatementsAsync(Guid taxFilingCaseId);
    Task<int> GetStatementCountByTaxFilingCaseAsync(Guid taxFilingCaseId);
}
