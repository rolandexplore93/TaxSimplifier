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
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly ILoggerManager _logger;

    public SubscriptionService(
        ISubscriptionRepository subscriptionRepository,
        ISubscriptionBillingRepository subscriptionBillingRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IFeatureEntitlementRepository featureEntitlementRepository,
        IFMTClassRepository fmtClassRepository,
        IServiceIntentRepository serviceIntentRepository,
        ILoggerManager logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _subscriptionBillingRepository = subscriptionBillingRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _featureEntitlementRepository = featureEntitlementRepository;
        _fmtClassRepository = fmtClassRepository;
        _serviceIntentRepository = serviceIntentRepository;
        _logger = logger;
    }

    public async Task<Subscription> CreateFreeTrialSubscriptionAsync(
        Guid userId,
        FMTClass fmtClass,
        int taxYear,
        string tin,
        Guid? serviceIntentId = null)
    {
        _logger.LogInfo("Creating free trial subscription for user {UserId}, TaxYear {TaxYear}", userId, taxYear);

        // TIN is required for all subscriptions (source of truth for uniqueness)
        if (string.IsNullOrWhiteSpace(tin))
        {
            throw new DomainException(
                userMessage: "TIN is required to activate a tax return subscription",
                logMessage: $"Missing TIN for user {userId} creating tax return subscription",
                errorCode: "TIN_REQUIRED",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        // Check if a tax plan already exists for this TIN and tax year (prevents duplicates)
        var existingTaxPlan = await _taxFilingCaseRepository.HasTaxPlanForTinAsync(userId, taxYear, tin);
        if (existingTaxPlan)
        {
            throw new DomainException(
                userMessage: "You already have a tax plan for this TIN and tax year",
                logMessage: $"User {userId} attempted to create duplicate tax plan for TIN {tin} in {taxYear}",
                errorCode: "TAX_PLAN_FOR_TIN_EXISTS",
                statusCode: StatusCodes.ConflictExceptionCode);
        }

        // Check if user already has a tax plan in this category (max 1 free trial per category per year)
        var categoryGroup = DomainUtil.GetTaxCategoryGroup((int)fmtClass.TaxReturnsPackageKey);
        var hasExistingInCategory = await _taxFilingCaseRepository.HasTaxPlanInCategoryAsync(userId, taxYear, categoryGroup);
        if (hasExistingInCategory)
        {
            throw new DomainException(
                userMessage: $"You already have a tax plan in this category for tax year {taxYear}",
                logMessage: $"User {userId} attempted to create duplicate tax plan in category {categoryGroup} for {taxYear}",
                errorCode: "TAX_PLAN_IN_CATEGORY_EXISTS",
                statusCode: StatusCodes.ConflictExceptionCode);
        }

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
        _logger.LogInfo("Subscription created: {SubscriptionId}", subscription.Id);

        // No billing record for free trial subscriptions. Billing is only created for paid subscriptions.

        var internalRefNo = await GenerateInternalReferenceNoAsync(taxYear);
        var taxFilingCase = new TaxFilingCase
        {
            Id = UUID.CreateVersion7(),
            InternalReferenceNo = internalRefNo,
            SubscriptionId = subscription.Id,
            UserId = userId,
            FMTClassId = fmtClass.Id,
            TaxYear = taxYear,
            TaxFilingStatus = TaxFilingStatus.BookkeepingOngoing,
            ClearedForTaxFiling = ClearedForTaxFiling.NotCleared,
            TIN = tin,
            CreatedAt = DateTime.UtcNow
        };

        await _taxFilingCaseRepository.CreateAsync(taxFilingCase);
        _logger.LogInfo("Tax filing case created: {InternalRefNo}", internalRefNo);

        var featureEntitlements = new List<FeatureEntitlement>();
        foreach (var feature in FreeTrialFeatureConfiguration.Features)
        {
            featureEntitlements.Add(new FeatureEntitlement
            {
                Id = UUID.CreateVersion7(),
                UserId = userId,
                SubscriptionId = subscription.Id,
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
        _logger.LogInfo("Feature entitlements created: {Count} features", featureEntitlements.Count);

        if (serviceIntentId.HasValue)
        {
            var serviceIntent = await _serviceIntentRepository.GetByIdAsync(serviceIntentId.Value);
            if (serviceIntent != null)
            {
                // Do not mark as Converted for free trial. Mark as TrialStarted instead.
                serviceIntent.Status = ServiceIntentStatus.FreeTrialStarted;
                serviceIntent.CreatedAt = serviceIntent.CreatedAt;
                serviceIntent.ConvertedAt = null;
                await _serviceIntentRepository.UpdateAsync(serviceIntent);
                _logger.LogInfo("ServiceIntent marked as trial started: {ServiceIntentId}", serviceIntentId.Value);
            }
        }

        _logger.LogInfo("Free trial subscription creation completed for user {UserId}", userId);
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

    public async Task<Subscription> CreatePaidSubscriptionAsync(
        Guid userId,
        Guid fmtClassId,
        int taxYear,
        string tin,
        PlanType planType,
        Guid paymentSessionId,
        Guid? serviceIntentId = null)
    {
        _logger.LogInfo("Creating paid subscription for user {UserId}, TaxYear {TaxYear}, PlanType {PlanType}",
            userId, taxYear, planType);

        var existingSubscription = await _subscriptionRepository.GetActiveSubscriptionByUserIdAndTaxYearAsync(userId, taxYear);
        if (existingSubscription != null)
        {
            throw new DomainException(
                userMessage: $"You already have an active subscription for tax year {taxYear}",
                logMessage: $"User {userId} already has active subscription for tax year {taxYear}",
                errorCode: "SUBSCRIPTION_ALREADY_EXISTS",
                statusCode: StatusCodes.ConflictExceptionCode);
        }

        var fmtClass = await _fmtClassRepository.GetByIdAsync(fmtClassId);
        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: "Invalid pricing plan selected",
                logMessage: $"FMTClass {fmtClassId} not found",
                errorCode: "FMT_CLASS_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        var endDate = new DateTime(taxYear, 12, 31);
        var price = planType == PlanType.PayOnce ? fmtClass.CostForPayOnce : fmtClass.CostForFourInstallment;

        var subscription = new Subscription
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            FMTClassId = fmtClassId,
            ServiceType = ServiceType.TaxReturns,
            PlanType = planType,
            SubscriptionStatus = SubscriptionStatus.Active,
            StartedAt = DateTime.UtcNow,
            EndsAt = endDate,
            TaxYear = taxYear,
            CreatedAt = DateTime.UtcNow
        };

        await _subscriptionRepository.CreateAsync(subscription);
        _logger.LogInfo("Paid subscription created: {SubscriptionId}", subscription.Id);

        var billing = new SubscriptionBilling
        {
            Id = UUID.CreateVersion7(),
            SubscriptionId = subscription.Id,
            BillingPlan = planType == PlanType.PayOnce ? BillingPlan.Annual : BillingPlan.Installment,
            Price = price,
            AmountPaid = planType == PlanType.PayOnce ? price : 0,
            BalanceRemaining = planType == PlanType.PayOnce ? 0 : price,
            BillingStatus = planType == PlanType.PayOnce ? BillingStatus.OnTrack : BillingStatus.OnTrack,
            LastPaymentAt = planType == PlanType.PayOnce ? DateTime.UtcNow : null,
            NextPaymentDueAt = planType != PlanType.PayOnce ? DateTime.UtcNow.AddMonths(1) : null,
            CreatedAt = DateTime.UtcNow
        };

        await _subscriptionBillingRepository.CreateAsync(billing);
        _logger.LogInfo("Billing record created for subscription: {SubscriptionId}", subscription.Id);

        var internalRefNo = await GenerateInternalReferenceNoAsync(taxYear);
        var taxFilingCase = new TaxFilingCase
        {
            Id = UUID.CreateVersion7(),
            InternalReferenceNo = internalRefNo,
            SubscriptionId = subscription.Id,
            UserId = userId,
            FMTClassId = fmtClassId,
            TaxYear = taxYear,
            TaxFilingStatus = TaxFilingStatus.BookkeepingOngoing,
            ClearedForTaxFiling = ClearedForTaxFiling.NotCleared,
            TIN = tin,
            CreatedAt = DateTime.UtcNow
        };

        await _taxFilingCaseRepository.CreateAsync(taxFilingCase);
        _logger.LogInfo("Tax filing case created: {InternalRefNo}", internalRefNo);

        var featureEntitlements = CreateFullFeatureEntitlements(userId, subscription.Id, endDate);
        await _featureEntitlementRepository.CreateBulkAsync(featureEntitlements);
        _logger.LogInfo("Full feature entitlements created: {Count} features", featureEntitlements.Count);

        if (serviceIntentId.HasValue)
        {
            var serviceIntent = await _serviceIntentRepository.GetByIdAsync(serviceIntentId.Value);
            if (serviceIntent != null)
            {
                serviceIntent.Status = ServiceIntentStatus.Converted;
                serviceIntent.ConvertedAt = DateTime.UtcNow;
                serviceIntent.SubscriptionId = subscription.Id;
                await _serviceIntentRepository.UpdateAsync(serviceIntent);
                _logger.LogInfo("ServiceIntent marked as converted: {ServiceIntentId}", serviceIntentId.Value);
            }
        }

        _logger.LogInfo("Paid subscription creation completed for user {UserId}", userId);
        return subscription;
    }

    private async Task<string> GenerateInternalReferenceNoAsync(int taxYear)
    {
        var nextNumber = await _taxFilingCaseRepository.GetNextSequentialNumberForTaxYearAsync(taxYear);
        return $"FMT-{taxYear}-{nextNumber:D6}";
    }

    private List<FeatureEntitlement> CreateFullFeatureEntitlements(Guid userId, Guid subscriptionId, DateTime endDate)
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
            PeriodEnd = endDate,
            CreatedAt = DateTime.UtcNow
        }).ToList();
    }
}
