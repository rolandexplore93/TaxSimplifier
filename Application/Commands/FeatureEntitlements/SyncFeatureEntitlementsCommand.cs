using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using MediatR;

namespace Application.Commands.FeatureEntitlements;

/// <summary>
/// Idempotent admin command that ensures every active subscription/tax filing case has the correct set of FeatureEntitlement rows matching PlanFeatureConfiguration.
/// - Creates missing entitlements for subscriptions that have none or partial rows.
/// - Updates existing entitlements whose limits/enabled state differ from current config.
/// - Preserves UsedCount on existing rows.
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.FeatureEntitlements)]
public class SyncFeatureEntitlementsCommand : IRequest<SyncFeatureEntitlementsResult>
{
}

public class SyncFeatureEntitlementsResult
{
    public int SubscriptionsProcessed { get; set; }
    public int EntitlementsCreated { get; set; }
    public int EntitlementsUpdated { get; set; }
    public int SubscriptionsSkipped { get; set; }
    public List<string> Warnings { get; set; } = new();
}

public class SyncFeatureEntitlementsCommandHandler : IRequestHandler<SyncFeatureEntitlementsCommand, SyncFeatureEntitlementsResult>
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;

    public SyncFeatureEntitlementsCommandHandler(
        ISubscriptionRepository subscriptionRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IFMTClassRepository fmtClassRepository,
        IFeatureEntitlementRepository featureEntitlementRepository,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILoggerManager logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _fmtClassRepository = fmtClassRepository;
        _featureEntitlementRepository = featureEntitlementRepository;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<SyncFeatureEntitlementsResult> Handle(
        SyncFeatureEntitlementsCommand request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var adminUserId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "SyncFeatureEntitlements: User ID is null",
            errorCode: ErrorCodes.AuthUnauthorized,
            statusCode: StatusCodes.Unauthorized);

        var result = new SyncFeatureEntitlementsResult();

        // Get all subscriptions
        var subscriptions = await _subscriptionRepository.GetAllAsync();
        var subscriptionList = subscriptions.ToList();

        _logger.LogInfo("SyncFeatureEntitlements: Processing {Count} subscriptions", subscriptionList.Count);

        foreach (var subscription in subscriptionList)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await SyncSubscriptionEntitlementsAsync(subscription, result, cancellationToken);
                result.SubscriptionsProcessed++;
            }
            catch (Exception ex)
            {
                result.SubscriptionsSkipped++;
                var warning = $"Subscription {subscription.Id} (User {subscription.UserId}): {ex.Message}";
                result.Warnings.Add(warning);
                _logger.LogWarning("SyncFeatureEntitlements skipped: {Warning}", warning);
            }
        }

        _logger.LogInfo("SyncFeatureEntitlements completed: {Processed} processed, {Created} created, {Updated} updated, {Skipped} skipped",
            result.SubscriptionsProcessed, result.EntitlementsCreated, result.EntitlementsUpdated, result.SubscriptionsSkipped);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.FEATURE_ENTITLEMENT_SYNC_COMPLETED,
            adminUserId,
            userContext.Email,
            userContext.Roles,
            userContext.IpAddress,
            null,
            null,
            new
            {
                result.SubscriptionsProcessed,
                result.EntitlementsCreated,
                result.EntitlementsUpdated,
                result.SubscriptionsSkipped,
                WarningCount = result.Warnings.Count
            },
            AuditSeverity.Warning);

        return result;
    }

    private async Task SyncSubscriptionEntitlementsAsync(
        Subscription subscription,
        SyncFeatureEntitlementsResult result,
        CancellationToken cancellationToken)
    {
        // Get the TaxFilingCase for this subscription
        var taxFilingCase = await _taxFilingCaseRepository.GetBySubscriptionIdAsync(subscription.Id);
        if (taxFilingCase == null)
        {
            throw new InvalidOperationException($"No TaxFilingCase found for SubscriptionId {subscription.Id}");

            //throw new DomainException()
        }

        // Get FMTClass for package key resolution
        var fmtClass = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
        if (fmtClass == null)
        {
            throw new InvalidOperationException($"FMTClass {subscription.FMTClassId} not found");
        }

        // Determine expected features based on plan type
        var planCategory = PlanFeatureConfiguration.ToPlanCategory(subscription.PlanType);
        var expectedFeatures = planCategory == PlanCategory.Free
            ? PlanFeatureConfiguration.FreeTrialFeatures
            : PlanFeatureConfiguration.GetFeaturesForPaidPlan(fmtClass.TaxReturnsPackageKey);

        // Get existing entitlements (tracked for potential update)
        var existingEntitlements = await _featureEntitlementRepository.FindTrackedAsync(s => s.SubscriptionId == subscription.Id);
        var existingByKey = existingEntitlements.ToDictionary(e => e.FeatureKey);

        var toCreate = new List<FeatureEntitlement>();
        var toUpdate = new List<FeatureEntitlement>();

        foreach (var feature in expectedFeatures)
        {
            if (existingByKey.TryGetValue(feature.FeatureKey, out var existing))
            {
                // Entitlement exists — check if limits/enabled state need updating
                var needsUpdate = false;

                if (existing.IsEnabled != feature.IsEnabled)
                {
                    existing.IsEnabled = feature.IsEnabled;
                    needsUpdate = true;
                }

                if (existing.UsageLimit != feature.UsageLimit)
                {
                    existing.UsageLimit = feature.UsageLimit;
                    needsUpdate = true;
                }

                // Backfill TaxFilingCaseId if missing
                if (existing.TaxFilingCaseId == null)
                {
                    existing.TaxFilingCaseId = taxFilingCase.Id;
                    needsUpdate = true;
                }

                if (needsUpdate)
                {
                    existing.UpdatedAt = DateTime.UtcNow;
                    toUpdate.Add(existing);
                }
            }
            else
            {
                // Entitlement missing — create it
                toCreate.Add(new FeatureEntitlement
                {
                    Id = UUID.CreateVersion7(),
                    UserId = subscription.UserId,
                    SubscriptionId = subscription.Id,
                    TaxFilingCaseId = taxFilingCase.Id,
                    FeatureKey = feature.FeatureKey,
                    IsEnabled = feature.IsEnabled,
                    UsageLimit = feature.UsageLimit,
                    UsedCount = 0,
                    PeriodStarts = subscription.StartedAt,
                    PeriodEnd = null,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        if (toCreate.Count > 0)
        {
            await _featureEntitlementRepository.CreateBulkAsync(toCreate);
            result.EntitlementsCreated += toCreate.Count;
        }
        if (toUpdate.Count > 0)
        {
            await _featureEntitlementRepository.UpdateBulkAsync(toUpdate);
            result.EntitlementsUpdated += toUpdate.Count;
        }
    }
}
