using Application.Exceptions;
using Domain.Aggregations;
using Domain.Entities;

namespace Application.Interfaces;

public interface ITaxFilingCaseRepository : IRepositoryCrud<TaxFilingCase, Guid>
{
    Task<TaxFilingCase?> GetBySubscriptionIdAsync(Guid subscriptionId);
    Task<TaxFilingCase?> GetByInternalReferenceNoAsync(string internalReferenceNo);
    Task<int> GetNextSequentialNumberForTaxYearAsync(int taxYear);
    Task<TaxFilingCase> CreateWithUniqueRefNoAsync(TaxFilingCase taxFilingCase, int taxYear, int maxRetries = 3);
    Task<IEnumerable<TaxFilingCase>> GetByUserIdAsync(Guid userId);
    Task<IEnumerable<TaxFilingCase>> GetByAssignedToAsync(Guid assignedToUserId);
    Task<IEnumerable<TaxFilingCase>> GetAllCasesAsync();
    Task<bool> HasTaxPlanForBusinessNameAsync(Guid userId, int taxYear, string businessName, string categoryGroup);
    Task<bool> HasTaxPlanInCategoryAsync(Guid userId, int taxYear, string categoryGroup);

    /// <summary>
    /// Checks if user has ever used a free trial in the specified category group (one free trial per category, ever).
    /// </summary>
    Task<bool> HasFreeTrialInCategoryAsync(Guid userId, string categoryGroup);

    Task<(IEnumerable<TaxFilingCaseDetailView> items, int totalCount)> GetTaxFilingCasesPagedAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates if user can create a new tax plan based on category rules:
    /// - PIT_INDIVIDUAL: Max 1 per user per year (personal tax)
    /// - PIT_BUSINESS/CIT_COMPANY: Multiple allowed, but each BusinessName must be unique per user per year
    /// Returns validation result with specific error if duplicate found.
    /// </summary>
    /// <param name="userId">The user ID</param>
    /// <param name="taxYear">The tax year</param>
    /// <param name="businessName">Business/company name (required for PIT_Business/CIT_Company)</param>
    /// <param name="categoryGroup">Category group from DomainUtil.GetTaxCategoryGroup (PIT_INDIVIDUAL, PIT_BUSINESS, CIT_COMPANY)</param>
    /// <returns>Validation result with IsValid flag and error details if invalid</returns>
    Task<TaxPlanValidationResult> ValidateNewTaxPlanAsync(Guid userId, int taxYear, string? businessName, string categoryGroup);
}

/// <summary>
/// Result of tax plan validation check
/// </summary>
public class TaxPlanValidationResult
{
    public bool IsValid { get; set; }
    public ErrorCodes ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }

    public static TaxPlanValidationResult Success() => new() { IsValid = true };

    public static TaxPlanValidationResult Fail(ErrorCodes errorCode, string errorMessage) => new()
    {
        IsValid = false,
        ErrorCode = errorCode,
        ErrorMessage = errorMessage
    };
}