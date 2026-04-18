using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;

namespace Infrastructure.Repositories;

public class BankStatementEntitlementService : IBankStatementEntitlementService
{
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;

    public BankStatementEntitlementService(IFeatureEntitlementRepository featureEntitlementRepository)
    {
        _featureEntitlementRepository = featureEntitlementRepository;
    }

    public async Task<FeatureEntitlement?> ValidateAsync(Guid userId, Guid taxFilingCaseId, CancellationToken cancellationToken)
    {
        var entitlement = await _featureEntitlementRepository.GetByTaxFilingCaseAndFeatureTrackedAsync(taxFilingCaseId, FeatureKey.BankStatementUpload, cancellationToken);

        // No entitlement row means no restriction (paid users)
        if (entitlement == null)
            return null;

        if (!entitlement.IsEnabled)
        {
            throw new DomainException(
                userMessage: UserMessages.ResourceNotEnabled,
                logMessage: $"User {userId}: BankStatementUpload entitlement is disabled for TaxFilingCase {taxFilingCaseId}",
                errorCode: ErrorCodes.FeatureNotEntitled,
                statusCode: StatusCodes.Forbidden);
        }

        if (entitlement.UsageLimit.HasValue && entitlement.UsedCount >= entitlement.UsageLimit.Value)
        {
            throw new DomainException(
                userMessage: $"You have reached your bank statement upload limit of {entitlement.UsageLimit.Value} for your current plan. Please upgrade to upload more bank statements.",
                logMessage: $"User {userId} exceeded bank statement upload limit: {entitlement.UsedCount}/{entitlement.UsageLimit.Value} for TaxFilingCase {taxFilingCaseId}",
                errorCode: ErrorCodes.UploadLimitExceeded,
                statusCode: StatusCodes.Forbidden);
        }

        return entitlement;
    }
}
