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

    public async Task ValidateAsync(Guid subscriptionId, Guid taxFilingCaseId, BookkeepingType type)
    {
        var entitlement = await _featureEntitlementRepository.GetBySubscriptionAndFeatureAsync(subscriptionId, FeatureKey.BookkeepingUpload);

        // No entitlement row means no restriction (paid users)
        if (entitlement == null)
            return;

        if (!entitlement.IsEnabled)
        {
            throw new DomainException(
                userMessage: UserMessages.ResourceNotEnabled,
                logMessage: $"BookkeepingUpload entitlement is disabled for subscription {subscriptionId}",
                errorCode: ErrorCodes.FeatureNotEntitled,
                statusCode: StatusCodes.Forbidden);
        }

        if (entitlement.UsageLimit.HasValue)
        {
            var currentCount = await _bookkeepingRepository.GetRecordCountByTaxFilingCaseAsync(taxFilingCaseId, type);
            var limitPerType = entitlement.UsageLimit.Value / 2;

            if (currentCount >= limitPerType)
            {
                var typeName = type == BookkeepingType.Inflow ? "income" : "expense";
                throw new DomainException(
                    userMessage: $"You have reached your {typeName} upload limit of {limitPerType} records for your current plan",
                    logMessage: $"User exceeded {type} upload limit: {currentCount}/{limitPerType}",
                    errorCode: ErrorCodes.UploadLimitExceeded,
                    statusCode: StatusCodes.Forbidden);
            }
        }
    }
}
