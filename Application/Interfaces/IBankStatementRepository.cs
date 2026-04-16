using Domain.Entities;

namespace Application.Interfaces;

public interface IBankStatementRepository : IRepositoryCrud<BankStatement, Guid>
{
    Task<IEnumerable<BankStatement>> GetByTaxFilingCaseIdAsync(Guid taxFilingCaseId);
    Task<IEnumerable<BankStatement>> GetByUserIdAsync(Guid userId);
    Task<BankStatement?> GetByTaxFilingCaseAndMonthYearAsync(Guid taxFilingCaseId, string month, int year);
    Task<IEnumerable<BankStatement>> GetAllByTaxFilingCaseAndMonthYearAsync(Guid taxFilingCaseId, string month, int year);
    Task<BankStatement?> GetByTaxFilingCaseAccountAndMonthYearAsync(Guid taxFilingCaseId, string accountNumber, string month, int year);
    Task<BankStatement?> GetByTaxFilingCaseBankAccountAndMonthYearAsync(Guid taxFilingCaseId, string bankName, string accountNumber, string month, int year);
    Task<IEnumerable<BankStatement>> GetUnreconciledStatementsAsync(Guid taxFilingCaseId);
    Task<int> GetStatementCountByTaxFilingCaseAsync(Guid taxFilingCaseId);
}
