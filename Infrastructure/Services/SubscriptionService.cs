using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Domain.Helpers;

namespace Infrastructure.Services;

public class SubscriptionService : ISubscriptionService
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ISubscriptionBillingRepository _subscriptionBillingRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly IVATRemittanceRepository _vatRemittanceRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly ILoggerManager _logger;

    public SubscriptionService(
        ISubscriptionRepository subscriptionRepository,
        ISubscriptionBillingRepository subscriptionBillingRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IFeatureEntitlementRepository featureEntitlementRepository,
        IVATRemittanceRepository vatRemittanceRepository,
        IFMTClassRepository fmtClassRepository,
        IServiceIntentRepository serviceIntentRepository,
        ILoggerManager logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _subscriptionBillingRepository = subscriptionBillingRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _featureEntitlementRepository = featureEntitlementRepository;
        _vatRemittanceRepository = vatRemittanceRepository;
        _fmtClassRepository = fmtClassRepository;
        _serviceIntentRepository = serviceIntentRepository;
        _logger = logger;
    }

    public async Task<Subscription> CreateFreeTrialSubscriptionAsync(
        Guid userId,
        FMTClass fmtClass,
        int taxYear,
        string? businessName = null,
        Guid? serviceIntentId = null)
    {
        _logger.LogInfo("User {UserId}: creating free trial tax profile subscription for TaxYear {TaxYear}", userId, taxYear);

        // Check if user has ever used a free trial in this category (one free trial per category, ever)
        var categoryGroup = DomainUtil.GetTaxCategoryGroup((int)fmtClass.TaxReturnsPackageKey);
        var hasUsedFreeTrial = await _taxFilingCaseRepository.HasFreeTrialInCategoryAsync(userId, categoryGroup);
        if (hasUsedFreeTrial)
        {
            throw new DomainException(
                userMessage: $"You have already used your free trial for this tax category",
                logMessage: $"User {userId}: attempted to use free trial again in {categoryGroup} tax category",
                errorCode: ErrorCodes.FreeTrialAlreadyUsed,
                statusCode: StatusCodes.Conflict);
        }

        // if (serviceIntentId.HasValue)

        // RO 17/01/26 free trial expiring to be determined by features limits and not dates
        // Determine free trial duration: Jan-April => 30 days, otherwise 14 days
        //var now = DateTime.UtcNow;
        //var freeTrialDays = (now.Month >= 1 && now.Month <= 4) ? 30 : 14;
        //var freeTrialEndDate = now.AddDays(freeTrialDays);

        var subscription = new Subscription
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            FMTClassId = fmtClass.Id,
            ServiceType = ServiceType.TaxReturns,
            PlanType = PlanType.FreeTrial,
            SubscriptionStatus = SubscriptionStatus.FreeTrial,
            StartedAt = DateTime.UtcNow,
            EndsAt = new DateTime(taxYear, 12, 31),
            FreeTrialEndsAt = null,
            TaxYear = taxYear,
            CreatedAt = DateTime.UtcNow
        };

        await _subscriptionRepository.CreateAsync(subscription);
        _logger.LogInfo("User {UserId}: subscription entry created: {SubscriptionId}", userId, subscription.Id);

        // No billing record for free trial subscriptions. Billing is only created for paid subscriptions. Proceed to create tax filing case and feature entitlements entries.

        var internalRefNo = await GenerateInternalReferenceNoAsync(taxYear, fmtClass.ClassName);
        var taxFilingCase = new TaxFilingCase
        {
            Id = UUID.CreateVersion7(),
            InternalReferenceNo = internalRefNo,
            SubscriptionId = subscription.Id,
            UserId = userId,
            FMTClassId = fmtClass.Id,
            TaxYear = taxYear,
            TaxFilingStatus = TaxFilingStatus.NotStarted,
            ClearedForTaxFiling = ClearedForTaxFiling.NotCleared,
            IsFromFreeTrial = true,
            BusinessName = businessName,
            CreatedAt = DateTime.UtcNow
        };

        await _taxFilingCaseRepository.CreateWithUniqueRefNoAsync(taxFilingCase, taxYear);
        _logger.LogInfo("User {UserId}: tax filing case {TaxFilingCaseId} with internal reference number {InternalRefNo} created", userId, taxFilingCase.Id, taxFilingCase.InternalReferenceNo);

        var featureEntitlements = new List<FeatureEntitlement>();
        var freeTrialFeatures = PlanFeatureConfiguration.FreeTrialFeatures;
        foreach (var feature in freeTrialFeatures)
        {
            featureEntitlements.Add(new FeatureEntitlement
            {
                Id = UUID.CreateVersion7(),
                UserId = userId,
                SubscriptionId = subscription.Id,
                TaxFilingCaseId = taxFilingCase.Id,
                FeatureKey = feature.FeatureKey,
                IsEnabled = feature.IsEnabled,
                UsageLimit = feature.UsageLimit,
                UsedCount = 0,
                PeriodStarts = DateTime.UtcNow,
                PeriodEnd = null,             // RO 17/01/26 free trial expiring to be determined by features limits and not dates
                CreatedAt = DateTime.UtcNow
            });
        }

        await _featureEntitlementRepository.CreateBulkAsync(featureEntitlements);
        _logger.LogInfo("User {UserId}: feature entitlements created - {Count} features", userId, featureEntitlements.Count);

        await CreateVATRemittanceRowsAsync(taxFilingCase.Id, taxYear);
        _logger.LogInfo("User {UserId}: VAT remittance rows created for TaxYear {TaxYear}", userId, taxYear);

        _logger.LogInfo("User {UserId}: free trial tax profile creation completed", userId);
        return subscription;
    }

    public async Task ExpireDueFreeTrialsAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        // Find subscriptions where FreeTrialEndsAt <= now and status is FreeTrial
        var dueTrials = await _subscriptionRepository.FindAsync(s => s.PlanType == PlanType.FreeTrial && s.FreeTrialEndsAt.HasValue && s.FreeTrialEndsAt <= now);
        foreach (var sub in dueTrials)
        {
            sub.SubscriptionStatus = SubscriptionStatus.Paused_FreeTrialExpired;
            await _subscriptionRepository.UpdateAsync(sub);

            // update related service intent if exists
            if (sub.Id != Guid.Empty)
            {
                var serviceIntent = await _serviceIntentRepository.SingleOrDefaultAsync(si => si.SubscriptionId == sub.Id);
                if (serviceIntent != null)
                {
                    serviceIntent.Status = ServiceIntentStatus.FreeTrialEnded;
                    await _serviceIntentRepository.UpdateAsync(serviceIntent);
                }
            }
        }
    }

    private async Task<string> GenerateInternalReferenceNoAsync(int taxYear, string className)
    {
        var nextNumber = await _taxFilingCaseRepository.GetNextSequentialNumberForTaxYearAsync(taxYear);
        //return $"FMT{taxYear}NG{nextNumber:D6}";
        var classPrefix = className.ToUpper().Replace(" ", "").Substring(0, Math.Min(3, className.Length));
        return $"FMTNG{classPrefix}{taxYear}{nextNumber:D6}";
    }

    private async Task CreateVATRemittanceRowsAsync(Guid taxFilingCaseId, int taxYear)
    {
        var rows = Enumerable.Range(1, 12)
            .Select(month => new VATRemittance(taxFilingCaseId, taxYear, month))
            .ToList();

        await _vatRemittanceRepository.CreateBulkAsync(rows);
    }

    private List<FeatureEntitlement> CreateFullFeatureEntitlements(Guid userId, Guid subscriptionId)
    {
        var allFeatures = Enum.GetValues<FeatureKey>();
        return allFeatures.Select(feature => new FeatureEntitlement
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            SubscriptionId = subscriptionId,
            FeatureKey = feature,
            IsEnabled = true,
            UsageLimit = null,
            UsedCount = 0,
            PeriodStarts = DateTime.UtcNow,
            PeriodEnd = null,
            CreatedAt = DateTime.UtcNow
        }).ToList();
    }
}
