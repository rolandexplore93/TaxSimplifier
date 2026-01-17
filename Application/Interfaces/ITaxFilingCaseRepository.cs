using Domain.Entities;

namespace Application.Interfaces;

public interface ITaxFilingCaseRepository : IRepositoryCrud<TaxFilingCase, Guid>
{
    Task<TaxFilingCase?> GetBySubscriptionIdAsync(Guid subscriptionId);
    Task<TaxFilingCase?> GetByInternalReferenceNoAsync(string internalReferenceNo);
    Task<int> GetNextSequentialNumberForTaxYearAsync(int taxYear);
    Task<IEnumerable<TaxFilingCase>> GetByUserIdAsync(Guid userId);
    Task<bool> HasTaxPlanForTinAsync(Guid userId, int taxYear, string tin);
    Task<bool> HasTaxPlanInCategoryAsync(Guid userId, int taxYear, string categoryGroup);
}
