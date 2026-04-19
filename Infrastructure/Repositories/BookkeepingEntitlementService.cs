using Application.Exceptions;
using Application.Interfaces;
using Domain.Enums;

namespace Infrastructure.Repositories;

public class BookkeepingEntitlementService : IBookkeepingEntitlementService
{
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly IBookkeepingRepository _bookkeepingRepository;

    public BookkeepingEntitlementService(
        IFeatureEntitlementRepository featureEntitlementRepository,
        IBookkeepingRepository bookkeepingRepository)
    {
        _featureEntitlementRepository = featureEntitlementRepository;
        _bookkeepingRepository = bookkeepingRepository;
    }

    public async Task ValidateAsync(Guid subscriptionId, Guid taxFilingCaseId, BookkeepingType type, EntryMethod entryMethod)
    {
        // Determine which feature key to check based on entry method
        var featureKey = entryMethod == EntryMethod.AIAssisted
            ? FeatureKey.AIAssistedBookkeepingUpload
            : FeatureKey.BookkeepingUpload;

        var entitlement = await _featureEntitlementRepository.GetBySubscriptionAndFeatureAsync(subscriptionId, featureKey);

        // No entitlement row = feature not configured for this plan
        if (entitlement == null)
        {
            throw new DomainException(
                userMessage: "This feature is not available on your current plan",
                logMessage: $"No {featureKey} entitlement found for subscription {subscriptionId}",
                errorCode: ErrorCodes.FeatureNotEntitled,
                statusCode: StatusCodes.Forbidden);
        }

        if (!entitlement.IsEnabled)
        {
            throw new DomainException(
                userMessage: "This feature is not available on your current plan",
                logMessage: $"{featureKey} entitlement is disabled for subscription {subscriptionId}",
                errorCode: ErrorCodes.FeatureNotEntitled,
                statusCode: StatusCodes.Forbidden);
        }

        if (!entitlement.UsageLimit.HasValue)
            return; // Unlimited

        // For free trial: BookkeepingUpload limit is shared between Manual and AI (10 total, 5 per type)
        // For paid plans: BookkeepingUpload is unlimited (no UsageLimit), AIAssistedBookkeepingUpload has its own limit
        var currentCount = await _bookkeepingRepository.GetRecordCountByTaxFilingCaseAsync(taxFilingCaseId, type);
        var limitPerType = entitlement.UsageLimit.Value / 2;

        if (currentCount >= limitPerType)
        {
            var typeName = type == BookkeepingType.Inflow ? "income" : "expense";
            throw new DomainException(
                userMessage: $"You have reached your {typeName} upload limit of {limitPerType} records for your current plan. Please upgrade your plan to increase your limit.",
                logMessage: $"User exceeded {featureKey} {type} upload limit: {currentCount}/{limitPerType}",
                errorCode: ErrorCodes.UploadLimitExceeded,
                statusCode: StatusCodes.Forbidden);
        }
    }
}
