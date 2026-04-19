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
        var counts = await _bookkeepingRepository.GetBookkeepingCountsAsync(taxFilingCaseId);

        // Gate 1: Overall bookkeeping limit (applies to ALL entry methods)
        var bookkeepingEntitlement = await _featureEntitlementRepository.GetBySubscriptionAndFeatureAsync(subscriptionId, FeatureKey.BookkeepingUpload);
        if (bookkeepingEntitlement == null)
        {
            throw new DomainException(
                userMessage: "This feature is not available on your current plan",
                logMessage: $"No BookkeepingUpload entitlement found for subscription {subscriptionId}",
                errorCode: ErrorCodes.FeatureNotEntitled,
                statusCode: StatusCodes.Forbidden);
        }
        if (!bookkeepingEntitlement.IsEnabled)
        {
            throw new DomainException(
                userMessage: "This feature is not available on your current plan",
                logMessage: $"BookkeepingUpload entitlement is disabled for subscription {subscriptionId}",
                errorCode: ErrorCodes.FeatureNotEntitled,
                statusCode: StatusCodes.Forbidden);
        }
        if (bookkeepingEntitlement.UsageLimit.HasValue && counts.TotalCount >= bookkeepingEntitlement.UsageLimit.Value)
        {
            throw new DomainException(
                userMessage: $"You have reached your bookkeeping upload limit of {bookkeepingEntitlement.UsageLimit.Value} records. Please upgrade your plan to increase your limit.",
                logMessage: $"User exceeded BookkeepingUpload limit: {counts.TotalCount}/{bookkeepingEntitlement.UsageLimit.Value}",
                errorCode: ErrorCodes.UploadLimitExceeded,
                statusCode: StatusCodes.Forbidden);
        }

        // Gate 2: AI-specific limit (only when entry method is AI-Assisted)
        if (entryMethod == EntryMethod.AIAssisted)
        {
            var aiEntitlement = await _featureEntitlementRepository.GetBySubscriptionAndFeatureAsync(subscriptionId, FeatureKey.AIAssistedBookkeepingUpload);
            if (aiEntitlement == null)
            {
                throw new DomainException(
                    userMessage: "AI-Assisted bookkeeping is not available on your current plan",
                    logMessage: $"No AIAssistedBookkeepingUpload entitlement found for subscription {subscriptionId}",
                    errorCode: ErrorCodes.FeatureNotEntitled,
                    statusCode: StatusCodes.Forbidden);
            }
            if (!aiEntitlement.IsEnabled)
            {
                throw new DomainException(
                    userMessage: "AI-Assisted bookkeeping is not available on your current plan",
                    logMessage: $"AIAssistedBookkeepingUpload entitlement is disabled for subscription {subscriptionId}",
                    errorCode: ErrorCodes.FeatureNotEntitled,
                    statusCode: StatusCodes.Forbidden);
            }
            if (aiEntitlement.UsageLimit.HasValue && counts.AIAssistedCount >= aiEntitlement.UsageLimit.Value)
            {
                throw new DomainException(
                    userMessage: $"You have reached your AI-Assisted bookkeeping limit of {aiEntitlement.UsageLimit.Value} records. Please upgrade your plan to increase your limit.",
                    logMessage: $"User exceeded AIAssistedBookkeepingUpload limit: {counts.AIAssistedCount}/{aiEntitlement.UsageLimit.Value}",
                    errorCode: ErrorCodes.UploadLimitExceeded,
                    statusCode: StatusCodes.Forbidden);
            }
        }
    }
}
