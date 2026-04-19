using Domain.Entities;

namespace Application.Interfaces;

public interface IBankStatementEntitlementService
{
    /// <summary>
    /// Validates the user's entitlement to upload bank statements.
    /// Returns the tracked entitlement entity for usage increment after upload.
    /// Throws if the feature is not available, disabled, or the usage limit is exceeded.
    /// </summary>
    Task<FeatureEntitlement> ValidateAsync(Guid userId, Guid taxFilingCaseId, CancellationToken cancellationToken = default);
}
