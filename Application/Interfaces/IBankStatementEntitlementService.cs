using Domain.Entities;

namespace Application.Interfaces;

public interface IBankStatementEntitlementService
{
    /// <summary>
    /// Returns the tracked entitlement entity for usage increment after upload, or null if no restriction applies (paid users).
    /// </summary>
    Task<FeatureEntitlement?> ValidateAsync(Guid userId, Guid taxFilingCaseId, CancellationToken cancellationToken = default);
}
