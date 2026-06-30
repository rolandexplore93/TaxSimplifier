using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Domain.Helpers;

namespace Infrastructure.Services;

public class PaymentFulfillmentService : IPaymentFulfillmentService
{
    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ISubscriptionBillingRepository _subscriptionBillingRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly IVATRemittanceRepository _vatRemittanceRepository;
    private readonly ILoggerManager _logger;

    public PaymentFulfillmentService(
        IServiceIntentRepository serviceIntentRepository,
        ISubscriptionRepository subscriptionRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ISubscriptionBillingRepository subscriptionBillingRepository,
        IFMTClassRepository fmtClassRepository,
        IFeatureEntitlementRepository featureEntitlementRepository,
        IVATRemittanceRepository vatRemittanceRepository,
        ILoggerManager logger)
    {
        _serviceIntentRepository = serviceIntentRepository;
        _subscriptionRepository = subscriptionRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _subscriptionBillingRepository = subscriptionBillingRepository;
        _fmtClassRepository = fmtClassRepository;
        _featureEntitlementRepository = featureEntitlementRepository;
        _vatRemittanceRepository = vatRemittanceRepository;
        _logger = logger;
    }


    public async Task<Guid?> FulfillServiceIntentPaymentAsync(
        Guid paymentSessionId,
        Guid serviceIntentId,
        Guid userId,
        string? businessName,
        decimal serviceValue)
    {
        var serviceIntent = await _serviceIntentRepository.GetByIdAsync(serviceIntentId);
        if (serviceIntent == null)
        {
            throw new DomainException(
                userMessage: "Service intent not found",
                logMessage: $"ServiceIntent {serviceIntentId} not found during fulfillment",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        if (serviceIntent.Status == ServiceIntentStatus.Converted)
        {
            _logger.LogWarning("ServiceIntent {ServiceIntentId} already converted. Skipping fulfillment.", serviceIntentId);
            return serviceIntent.SubscriptionId; // Return existing SubscriptionId for idempotency
        }

        if (serviceIntent.ServiceType != ServiceType.TaxReturns)
        {
            throw new DomainException(
                userMessage: "Only tax returns service is currently supported",
                logMessage: $"ServiceType {serviceIntent.ServiceType} fulfillment not implemented",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: StatusCodes.BadRequest);
        }

        // Prefer metadata businessName (from payment), fall back to serviceIntent.BusinessName
        businessName = !string.IsNullOrWhiteSpace(businessName) ? businessName.Trim() : serviceIntent.BusinessName;

        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync((TaxReturnsPackageKey)serviceIntent.SelectedPackage);
        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: UserMessages.InvalidPricingPlan,
                logMessage: $"FMTClass not found for package {serviceIntent.SelectedPackage}",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        var taxYear = serviceIntent.CreatedAt.Year;
        var subscription = new Subscription
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            ServiceType = ServiceType.TaxReturns,
            FMTClassId = fmtClass.Id,
            TaxYear = taxYear,
            PlanType = serviceIntent.PlanType,
            SubscriptionStatus = SubscriptionStatus.Active,
            StartedAt = DateTime.UtcNow,
            EndsAt = new DateTime(taxYear, 12, 31),
            CreatedAt = DateTime.UtcNow
        };

        await _subscriptionRepository.CreateAsync(subscription);

        var referenceNo = await GenerateTaxFilingReferenceAsync(taxYear, fmtClass.ClassName);

        var taxFilingCase = new TaxFilingCase
        {
            Id = UUID.CreateVersion7(),
            InternalReferenceNo = referenceNo,
            SubscriptionId = subscription.Id,
            UserId = userId,
            FMTClassId = fmtClass.Id,
            TaxYear = taxYear,
            TaxFilingStatus = TaxFilingStatus.NotStarted,
            ClearedForTaxFiling = ClearedForTaxFiling.NotCleared,
            BusinessName = businessName,
            CreatedAt = DateTime.UtcNow
        };

        await _taxFilingCaseRepository.CreateAsync(taxFilingCase);

        var totalPrice = DomainUtil.GetTotalPrice(fmtClass, serviceIntent.PlanType);
        var balanceRemaining = totalPrice - serviceValue;
        var billingStatus = DomainUtil.GetBillingStatus(serviceIntent.PlanType, balanceRemaining, 1);
        var nextPaymentDueAt = DomainUtil.CalculateNextInstallmentDueDate(
            subscription.StartedAt,
            taxYear,
            serviceIntent.PlanType,
            1);

        var subscriptionBilling = new SubscriptionBilling
        {
            Id = UUID.CreateVersion7(),
            SubscriptionId = subscription.Id,
            BillingPlan = DomainUtil.GetBillingPlan(serviceIntent.PlanType),
            Price = totalPrice,
            AmountPaid = serviceValue,
            BalanceRemaining = Math.Max(0, balanceRemaining),
            NextPaymentDueAt = nextPaymentDueAt,
            LastPaymentAt = DateTime.UtcNow,
            BillingStatus = billingStatus,
            CreatedAt = DateTime.UtcNow
        };

        await _subscriptionBillingRepository.CreateAsync(subscriptionBilling);
        await CreateFeatureEntitlementsAsync(subscription.Id, userId, taxFilingCase.Id, fmtClass.TaxReturnsPackageKey);
        await CreateVATRemittanceRowsAsync(taxFilingCase.Id, taxYear);

        serviceIntent.Status = ServiceIntentStatus.Converted;
        serviceIntent.ConvertedAt = DateTime.UtcNow;
        serviceIntent.SubscriptionId = subscription.Id;
        await _serviceIntentRepository.UpdateAsync(serviceIntent);

        _logger.LogInfo("Payment fulfilled for ServiceIntent {ServiceIntentId}. Created Subscription {SubscriptionId}, TaxFilingCase {TaxFilingCaseId}",
                 serviceIntentId, subscription.Id, taxFilingCase.Id);

        return subscription.Id;
    }

    public async Task<Guid?> FulfillTaxPlanSubscriptionPaymentAsync(
        Guid paymentSessionId,
        Guid userId,
        Guid? subscriptionId,
        Guid fmtClassId,
        PlanType planType,
        int taxYear,
        string? businessName,
        int? installmentNumber,
        decimal serviceValue)
    {
        var fmtClass = await _fmtClassRepository.GetByIdAsync(fmtClassId);
        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: UserMessages.InvalidPricingPlan,
                logMessage: $"FMTClass {fmtClassId} not found during tax plan subscription fulfillment",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        if (subscriptionId.HasValue)
        {
            await HandleExistingSubscriptionPayment(subscriptionId.Value, userId, fmtClass, planType, installmentNumber, serviceValue);
            return subscriptionId.Value;
        }
        else
        {
            // create subscription, billing, and tax filing case
            var newSubscriptionId = await HandleNewSubscriptionPayment(paymentSessionId, userId, fmtClass, planType, taxYear, businessName, installmentNumber, serviceValue);
            return newSubscriptionId;
        }
    }

    private async Task HandleExistingSubscriptionPayment(
        Guid subscriptionId,
        Guid userId,
        FMTClass fmtClass,
        PlanType planType,
        int? installmentNumber,
        decimal serviceValue)
    {
        var subscription = await _subscriptionRepository.GetByIdAsync(subscriptionId);
        if (subscription == null)
        {
            throw new DomainException(
                userMessage: UserMessages.SubscriptionNotFound,
                logMessage: $"Subscription {subscriptionId} not found during fulfillment",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        // Verify ownership
        if (subscription.UserId != userId)
        {
            throw new DomainException(
                userMessage: UserMessages.SubscriptionNotFound,
                logMessage: $"Subscription {subscriptionId} does not belong to user {userId}",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        // Get subscription billing
        var subscriptionBilling = await _subscriptionBillingRepository.GetBySubscriptionIdAsync(subscriptionId);

        if (subscription.SubscriptionStatus == SubscriptionStatus.FreeTrial || subscription.SubscriptionStatus == SubscriptionStatus.Paused_FreeTrialExpired ||
            subscription.SubscriptionStatus == SubscriptionStatus.Paused_PlanUpgradeRequired)
        {
            // Upgrade from free trial or paused state
            await HandleSubscriptionUpgrade(subscription, subscriptionBilling, fmtClass, planType, installmentNumber, serviceValue);
        }
        else if (installmentNumber.HasValue && installmentNumber > 1)
        {
            // Installment payment for active subscription
            await HandleInstallmentPayment(subscription, subscriptionBilling, installmentNumber.Value, serviceValue);
        }
        else
        {
            _logger.LogWarning("Unexpected payment for subscription {SubscriptionId} with status {Status}",
                subscriptionId, subscription.SubscriptionStatus);
        }
    }

    private async Task HandleSubscriptionUpgrade(
        Subscription subscription,
        SubscriptionBilling? existingBilling,
        FMTClass fmtClass,
        PlanType planType,
        int? installmentNumber,
        decimal serviceValue)
    {
        // Update subscription status and plan type
        subscription.SubscriptionStatus = SubscriptionStatus.Active;
        subscription.PlanType = planType;
        subscription.UpdatedAt = DateTime.UtcNow;
        await _subscriptionRepository.UpdateAsync(subscription);

        var totalPrice = DomainUtil.GetTotalPrice(fmtClass, planType);

        // serviceValue = the service value being fulfilled (e.g., per-installment amount)
        // This is what we track in billing, not the actual cash paid (which may have discounts)
        var currentInstallment = installmentNumber ?? 1;
        var balanceRemaining = totalPrice - serviceValue;
        var billingStatus = DomainUtil.GetBillingStatus(planType, balanceRemaining, currentInstallment);
        var nextPaymentDueAt = DomainUtil.CalculateNextInstallmentDueDate(
            subscription.StartedAt,
            subscription.TaxYear,
            planType,
            currentInstallment);

        if (existingBilling != null)
        {
            // Update existing billing record
            existingBilling.BillingPlan = DomainUtil.GetBillingPlan(planType);
            existingBilling.Price = totalPrice;
            existingBilling.AmountPaid = serviceValue;
            existingBilling.BalanceRemaining = Math.Max(0, balanceRemaining);
            existingBilling.LastPaymentAt = DateTime.UtcNow;
            existingBilling.NextPaymentDueAt = nextPaymentDueAt;
            existingBilling.BillingStatus = billingStatus;
            existingBilling.UpdatedAt = DateTime.UtcNow;
            await _subscriptionBillingRepository.UpdateAsync(existingBilling);
        }
        else
        {
            // Create new billing record
            var subscriptionBilling = new SubscriptionBilling
            {
                Id = UUID.CreateVersion7(),
                SubscriptionId = subscription.Id,
                BillingPlan = DomainUtil.GetBillingPlan(planType),
                Price = totalPrice,
                AmountPaid = serviceValue,
                BalanceRemaining = Math.Max(0, balanceRemaining),
                NextPaymentDueAt = nextPaymentDueAt,
                LastPaymentAt = DateTime.UtcNow,
                BillingStatus = billingStatus,
                CreatedAt = DateTime.UtcNow
            };
            await _subscriptionBillingRepository.CreateAsync(subscriptionBilling);
        }

        _logger.LogInfo("Subscription {SubscriptionId} upgraded successfully. Status: Active, PlanType: {PlanType}, ServiceValue: {ServiceValue}", subscription.Id, planType, serviceValue);

        // Update entitlements from free trial limits to paid plan limits
        var taxFilingCase = await _taxFilingCaseRepository.GetBySubscriptionIdAsync(subscription.Id);
        await UpgradeFeatureEntitlementsAsync(subscription.Id, subscription.UserId, taxFilingCase!.Id, fmtClass.TaxReturnsPackageKey);
    }

    private async Task HandleInstallmentPayment(
        Subscription subscription,
        SubscriptionBilling? existingBilling,
        int installmentNumber,
        decimal serviceValue)
    {
        if (existingBilling == null)
        {
            _logger.LogWarning("No billing record found for installment payment on subscription {SubscriptionId}", subscription.Id);
            return;
        }

        // serviceValue = the service value being fulfilled (per-installment amount)
        // This is what we track in billing, not the actual cash paid
        existingBilling.AmountPaid += serviceValue;
        existingBilling.BalanceRemaining = Math.Max(0, existingBilling.BalanceRemaining - serviceValue);
        existingBilling.LastPaymentAt = DateTime.UtcNow;

        // Calculate billing status and next payment due date
        existingBilling.BillingStatus = DomainUtil.GetBillingStatus(
            subscription.PlanType,
            existingBilling.BalanceRemaining,
            installmentNumber);

        existingBilling.NextPaymentDueAt = DomainUtil.CalculateNextInstallmentDueDate(
            subscription.StartedAt,
            subscription.TaxYear,
            subscription.PlanType,
            installmentNumber);

        existingBilling.UpdatedAt = DateTime.UtcNow;
        await _subscriptionBillingRepository.UpdateAsync(existingBilling);

        _logger.LogInfo("Installment {InstallmentNumber} payment processed for subscription {SubscriptionId}. ServiceValue: {ServiceValue}, Remaining: {Remaining}",
            installmentNumber, subscription.Id, serviceValue, existingBilling.BalanceRemaining);
    }

    private async Task<Guid?> HandleNewSubscriptionPayment(
        Guid paymentSessionId,
        Guid userId,
        FMTClass fmtClass,
        PlanType planType,
        int taxYear,
        string? businessName,
        int? installmentNumber,
        decimal serviceValue)
    {
        // Safety idempotency check - primary validation should happen BEFORE payment in InitializePaymentCommand
        // This is a fallback in case of race conditions or webhook retries
        var categoryGroup = DomainUtil.GetTaxCategoryGroup((int)fmtClass.TaxReturnsPackageKey);
        var validationResult = await _taxFilingCaseRepository.ValidateNewTaxPlanAsync(userId, taxYear, businessName, categoryGroup);

        if (!validationResult.IsValid)
        {
            _logger.LogWarning("Tax plan validation failed during fulfillment for user {UserId}: {ErrorCode}. Skipping (idempotency).",
                userId, validationResult.ErrorCode);

            // Find existing subscription to return for idempotency. Match by the same uniqueness criteria used in ValidateNewTaxPlanAsync:
            // - PIT_Individual: one per year, so TaxYear + category is enough
            // - PIT_Business/CIT_Company: unique by BusinessName per year
            var existingCases = await _taxFilingCaseRepository.GetByUserIdAsync(userId);
            var matchingCase = existingCases.FirstOrDefault(c =>
                c.TaxYear == taxYear &&
                c.FMTClassId == fmtClass.Id &&
                (categoryGroup == TaxCategoryName.PIT_Individuals || c.BusinessName == businessName));
            return matchingCase?.SubscriptionId;
        }

        // Create new subscription
        var subscription = new Subscription
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            ServiceType = ServiceType.TaxReturns,
            FMTClassId = fmtClass.Id,
            TaxYear = taxYear,
            PlanType = planType,
            SubscriptionStatus = SubscriptionStatus.Active,
            StartedAt = DateTime.UtcNow,
            EndsAt = new DateTime(taxYear, 12, 31),
            CreatedAt = DateTime.UtcNow
        };

        await _subscriptionRepository.CreateAsync(subscription);

        // Create tax filing case
        var referenceNo = await GenerateTaxFilingReferenceAsync(taxYear, fmtClass.ClassName);
        var taxFilingCase = new TaxFilingCase
        {
            Id = UUID.CreateVersion7(),
            InternalReferenceNo = referenceNo,
            SubscriptionId = subscription.Id,
            UserId = userId,
            FMTClassId = fmtClass.Id,
            TaxYear = taxYear,
            TaxFilingStatus = TaxFilingStatus.NotStarted,
            ClearedForTaxFiling = ClearedForTaxFiling.NotCleared,
            BusinessName = businessName,
            CreatedAt = DateTime.UtcNow
        };

        await _taxFilingCaseRepository.CreateAsync(taxFilingCase);

        // Create subscription billing
        // serviceValue = the service value being fulfilled (per-installment amount)
        // This is what we track in billing, not the actual cash paid
        var totalPrice = DomainUtil.GetTotalPrice(fmtClass, planType);

        var currentInstallment = installmentNumber ?? 1;
        var balanceRemaining = totalPrice - serviceValue;
        var billingStatus = DomainUtil.GetBillingStatus(planType, balanceRemaining, currentInstallment);
        var nextPaymentDueAt = DomainUtil.CalculateNextInstallmentDueDate(
            subscription.StartedAt,
            taxYear,
            planType,
            currentInstallment);

        var subscriptionBilling = new SubscriptionBilling
        {
            Id = UUID.CreateVersion7(),
            SubscriptionId = subscription.Id,
            BillingPlan = DomainUtil.GetBillingPlan(planType),
            Price = totalPrice,
            AmountPaid = serviceValue,
            BalanceRemaining = Math.Max(0, balanceRemaining),
            NextPaymentDueAt = nextPaymentDueAt,
            LastPaymentAt = DateTime.UtcNow,
            BillingStatus = billingStatus,
            CreatedAt = DateTime.UtcNow
        };

        await _subscriptionBillingRepository.CreateAsync(subscriptionBilling);
        await CreateFeatureEntitlementsAsync(subscription.Id, userId, taxFilingCase.Id, fmtClass.TaxReturnsPackageKey);
        await CreateVATRemittanceRowsAsync(taxFilingCase.Id, taxYear);

        _logger.LogInfo("New tax plan subscription fulfilled for User {UserId}. Subscription: {SubscriptionId}, TaxFilingCase: {TaxFilingCaseId}, TaxYear: {TaxYear}, ServiceValue: {ServiceValue}",
            userId, subscription.Id, taxFilingCase.Id, taxYear, serviceValue);

        return subscription.Id;
    }

    public async Task FulfillTaxProfileActivationPaymentAsync(
        Guid paymentSessionId,
        Guid userId,
        List<Guid> taxFilingCaseIds,
        decimal pricePerProfile)
    {
        if (taxFilingCaseIds == null || taxFilingCaseIds.Count == 0)
        {
            _logger.LogWarning("FulfillTaxProfileActivation: No tax filing case ids provided for PaymentSession {PaymentSessionId}", paymentSessionId);
            return;
        }

        var activatedCount = 0;

        foreach (var taxFilingCaseId in taxFilingCaseIds.Distinct())
        {
            var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(taxFilingCaseId);
            if (taxFilingCase == null)
            {
                _logger.LogWarning("FulfillTaxProfileActivation: TaxFilingCase {TaxFilingCaseId} not found. Skipping.", taxFilingCaseId);
                continue;
            }

            var subscription = await _subscriptionRepository.GetByIdAsync(taxFilingCase.SubscriptionId);
            if (subscription == null)
            {
                _logger.LogWarning("FulfillTaxProfileActivation: Subscription {SubscriptionId} not found for TaxFilingCase {TaxFilingCaseId}. Skipping.", taxFilingCase.SubscriptionId, taxFilingCaseId);
                continue;
            }

            // Activate the subscription (idempotent — safe to re-run on webhook retries)
            subscription.SubscriptionStatus = SubscriptionStatus.Active;
            subscription.UpdatedAt = DateTime.UtcNow;
            await _subscriptionRepository.UpdateAsync(subscription);

            var billing = await _subscriptionBillingRepository.GetBySubscriptionIdAsync(subscription.Id);
            if (billing == null)
            {
                billing = new SubscriptionBilling
                {
                    Id = UUID.CreateVersion7(),
                    SubscriptionId = subscription.Id,
                    BillingPlan = BillingPlan.PayOnce,
                    Price = pricePerProfile,
                    AmountPaid = pricePerProfile,
                    BalanceRemaining = 0,
                    NextPaymentDueAt = null,
                    LastPaymentAt = DateTime.UtcNow,
                    BillingStatus = BillingStatus.Settled,
                    CreatedAt = DateTime.UtcNow
                };
                await _subscriptionBillingRepository.CreateAsync(billing);
            }
            else
            {
                billing.BillingPlan = BillingPlan.PayOnce;
                billing.Price = pricePerProfile;
                billing.AmountPaid = pricePerProfile;
                billing.BalanceRemaining = 0;
                billing.NextPaymentDueAt = null;
                billing.LastPaymentAt = DateTime.UtcNow;
                billing.BillingStatus = BillingStatus.Settled;
                billing.UpdatedAt = DateTime.UtcNow;
                await _subscriptionBillingRepository.UpdateAsync(billing);
            }

            activatedCount++;
            _logger.LogInfo("FulfillTaxProfileActivation: Activated Subscription {SubscriptionId} (TaxFilingCase {TaxFilingCaseId}) for TPN {UserId}", subscription.Id, taxFilingCaseId, userId);
        }

        _logger.LogInfo("FulfillTaxProfileActivation: Activated {Count} tax profile(s) for PaymentSession {PaymentSessionId}, TPN {UserId}", activatedCount, paymentSessionId, userId);
    }

    private async Task<string> GenerateTaxFilingReferenceAsync(int taxYear, string className)
    {
        var sequentialNumber = await _taxFilingCaseRepository.GetNextSequentialNumberForTaxYearAsync(taxYear);
        return DomainUtil.GenerateTaxFilingInternalReferenceNo(taxYear, className, sequentialNumber);
    }

    private async Task UpgradeFeatureEntitlementsAsync(Guid subscriptionId, Guid userId, Guid taxFilingCaseId, TaxReturnsPackageKey packageKey)
    {
        var existingEntitlements = await _featureEntitlementRepository.GetBySubscriptionIdAsync(subscriptionId);
        var existingByKey = existingEntitlements.ToDictionary(e => e.FeatureKey);

        var paidFeatures = PlanFeatureConfiguration.GetFeaturesForPaidPlan(packageKey);

        foreach (var feature in paidFeatures)
        {
            if (existingByKey.TryGetValue(feature.FeatureKey, out var existing))
            {
                // Update existing entitlement to paid limits, preserve UsedCount
                var tracked = await _featureEntitlementRepository.GetByTaxFilingCaseAndFeatureTrackedAsync(existing.TaxFilingCaseId ?? Guid.Empty, feature.FeatureKey);
                if (tracked != null)
                {
                    tracked.IsEnabled = feature.IsEnabled;
                    tracked.UsageLimit = feature.UsageLimit;
                    tracked.UpdatedAt = DateTime.UtcNow;
                    await _featureEntitlementRepository.UpdateAsync(tracked);
                }
            }
            else
            {
                // New feature not available in free trial — create it
                var entitlement = new FeatureEntitlement
                {
                    Id = UUID.CreateVersion7(),
                    UserId = userId,
                    SubscriptionId = subscriptionId,
                    TaxFilingCaseId = taxFilingCaseId,
                    FeatureKey = feature.FeatureKey,
                    IsEnabled = feature.IsEnabled,
                    UsageLimit = feature.UsageLimit,
                    UsedCount = 0,
                    PeriodStarts = DateTime.UtcNow,
                    PeriodEnd = null,
                    CreatedAt = DateTime.UtcNow
                };
                await _featureEntitlementRepository.CreateAsync(entitlement);
            }
        }

        _logger.LogInfo("Upgraded feature entitlements to paid plan for Subscription {SubscriptionId}", subscriptionId);
    }

    private async Task CreateFeatureEntitlementsAsync(Guid subscriptionId, Guid userId, Guid taxFilingCaseId, TaxReturnsPackageKey packageKey)
    {
        var paidFeatures = PlanFeatureConfiguration.GetFeaturesForPaidPlan(packageKey);
        var entitlements = paidFeatures.Select(feature => new FeatureEntitlement
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            SubscriptionId = subscriptionId,
            TaxFilingCaseId = taxFilingCaseId,
            FeatureKey = feature.FeatureKey,
            IsEnabled = feature.IsEnabled,
            UsageLimit = feature.UsageLimit,
            UsedCount = 0,
            PeriodStarts = DateTime.UtcNow,
            PeriodEnd = null,
            CreatedAt = DateTime.UtcNow
        }).ToList();

        await _featureEntitlementRepository.CreateBulkAsync(entitlements);

        _logger.LogInfo("Created {Count} paid feature entitlements for Subscription {SubscriptionId}", entitlements.Count, subscriptionId);
    }

    private async Task CreateVATRemittanceRowsAsync(Guid taxFilingCaseId, int taxYear)
    {
        var rows = Enumerable.Range(1, 12)
            .Select(month => new VATRemittance(taxFilingCaseId, taxYear, month))
            .ToList();

        await _vatRemittanceRepository.CreateBulkAsync(rows);
        _logger.LogInfo("Created 12 VAT remittance rows for TaxFilingCase {TaxFilingCaseId}, TaxYear {TaxYear}", taxFilingCaseId, taxYear);
    }
}
