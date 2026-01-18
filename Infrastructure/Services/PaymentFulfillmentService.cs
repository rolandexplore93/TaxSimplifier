using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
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
    private readonly ILoggerManager _logger;

    public PaymentFulfillmentService(
        IServiceIntentRepository serviceIntentRepository,
        ISubscriptionRepository subscriptionRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ISubscriptionBillingRepository subscriptionBillingRepository,
        IFMTClassRepository fmtClassRepository,
        IFeatureEntitlementRepository featureEntitlementRepository,
        ILoggerManager logger)
    {
        _serviceIntentRepository = serviceIntentRepository;
        _subscriptionRepository = subscriptionRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _subscriptionBillingRepository = subscriptionBillingRepository;
        _fmtClassRepository = fmtClassRepository;
        _featureEntitlementRepository = featureEntitlementRepository;
        _logger = logger;
    }

    public async Task FulfillServiceIntentPaymentAsync(Guid paymentSessionId, Guid serviceIntentId, Guid userId)
    {
        var serviceIntent = await _serviceIntentRepository.GetByIdAsync(serviceIntentId);
        if (serviceIntent == null)
        {
            throw new DomainException(
                userMessage: "Service intent not found",
                logMessage: $"ServiceIntent {serviceIntentId} not found during fulfillment",
                errorCode: "SERVICE_INTENT_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (serviceIntent.Status == ServiceIntentStatus.Converted)
        {
            _logger.LogWarning("ServiceIntent {ServiceIntentId} already converted. Skipping fulfillment.", serviceIntentId);
            return;
        }

        if (serviceIntent.ServiceType != ServiceType.TaxReturns)
        {
            throw new DomainException(
                userMessage: "Only tax returns service is currently supported",
                logMessage: $"ServiceType {serviceIntent.ServiceType} fulfillment not implemented",
                errorCode: "SERVICE_TYPE_NOT_SUPPORTED",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync((TaxReturnsPackageKey)serviceIntent.SelectedPackage);
        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: "Invalid pricing plan",
                logMessage: $"FMTClass not found for package {serviceIntent.SelectedPackage}",
                errorCode: "FMT_CLASS_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        var taxYear = serviceIntent.ExpiresAt?.Year ?? DateTime.UtcNow.Year;

        var existingSubscription = await _subscriptionRepository.GetActiveSubscriptionByUserIdAndTaxYearAsync(userId, taxYear);
        if (existingSubscription != null)
        {
            _logger.LogWarning("User {UserId} already has active subscription for year {TaxYear}. Skipping.", userId, taxYear);
            return;
        }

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
            TIN = string.Empty,
            CreatedAt = DateTime.UtcNow
        };

        await _taxFilingCaseRepository.CreateAsync(taxFilingCase);

        var totalPrice = serviceIntent.PlanType == PlanType.PayOnce
                    ? fmtClass.CostForPayOnce
                    : fmtClass.CostForFourInstallment;

        // Service intent flow assumes full payment upfront
        var subscriptionBilling = new SubscriptionBilling
        {
            Id = UUID.CreateVersion7(),
            SubscriptionId = subscription.Id,
            BillingPlan = DomainUtil.GetBillingPlan(serviceIntent.PlanType),
            Price = totalPrice,
            AmountPaid = totalPrice,
            BalanceRemaining = 0,
            NextPaymentDueAt = null,
            LastPaymentAt = DateTime.UtcNow,
            BillingStatus = BillingStatus.Settled,
            CreatedAt = DateTime.UtcNow
        };

        await _subscriptionBillingRepository.CreateAsync(subscriptionBilling);

        await CreateFeatureEntitlementsAsync(subscription.Id);

        serviceIntent.Status = ServiceIntentStatus.Converted;
        serviceIntent.ConvertedAt = DateTime.UtcNow;
        serviceIntent.SubscriptionId = subscription.Id;
        await _serviceIntentRepository.UpdateAsync(serviceIntent);

        _logger.LogInfo("Payment fulfilled for ServiceIntent {ServiceIntentId}. Created Subscription {SubscriptionId}, TaxFilingCase {TaxFilingCaseId}",
                 serviceIntentId, subscription.Id, taxFilingCase.Id);
    }

    //public async Task FulfillDirectTaxPlanPaymentAsync(Guid paymentSessionId, Guid userId, Guid fmtClassId, PlanType planType, int taxYear)
    //{
    //    var fmtClass = await _fmtClassRepository.GetByIdAsync(fmtClassId);
    //    if (fmtClass == null)
    //    {
    //        throw new DomainException(
    //            userMessage: "Invalid pricing plan",
    //            logMessage: $"FMTClass {fmtClassId} not found during direct fulfillment",
    //            errorCode: "FMT_CLASS_NOT_FOUND",
    //            statusCode: StatusCodes.NotFoundExceptionCode);
    //    }

    //    var existingSubscription = await _subscriptionRepository.GetActiveSubscriptionByUserIdAndTaxYearAsync(userId, taxYear);
    //    if (existingSubscription != null)
    //    {
    //        _logger.LogWarning("User {UserId} already has active subscription for year {TaxYear}. Skipping.", userId, taxYear);
    //        return;
    //    }

    //    var subscription = new Subscription
    //    {
    //        Id = UUID.CreateVersion7(),
    //        UserId = userId,
    //        ServiceType = ServiceType.TaxReturns,
    //        FMTClassId = fmtClass.Id,
    //        TaxYear = taxYear,
    //        PlanType = planType,
    //        SubscriptionStatus = SubscriptionStatus.Active,
    //        StartedAt = DateTime.UtcNow,
    //        EndsAt = new DateTime(taxYear, 12, 31),
    //        CreatedAt = DateTime.UtcNow
    //    };

    //    await _subscriptionRepository.CreateAsync(subscription);

    //    var referenceNo = await GenerateTaxFilingReferenceAsync(taxYear, fmtClass.ClassName);

    //    var taxFilingCase = new TaxFilingCase
    //    {
    //        Id = UUID.CreateVersion7(),
    //        InternalReferenceNo = referenceNo,
    //        SubscriptionId = subscription.Id,
    //        UserId = userId,
    //        FMTClassId = fmtClass.Id,
    //        TaxYear = taxYear,
    //        TaxFilingStatus = TaxFilingStatus.NotStarted,
    //        ClearedForTaxFiling = ClearedForTaxFiling.NotCleared,
    //        TIN = string.Empty,
    //        CreatedAt = DateTime.UtcNow
    //    };

    //    await _taxFilingCaseRepository.CreateAsync(taxFilingCase);

    //    var totalPrice = planType == PlanType.PayOnce
    //        ? fmtClass.CostForPayOnce
    //        : fmtClass.CostForFourInstallment;

    //    // Direct tax plan flow assumes full payment upfront
    //    var subscriptionBilling = new SubscriptionBilling
    //    {
    //        Id = UUID.CreateVersion7(),
    //        SubscriptionId = subscription.Id,
    //        BillingPlan = DomainUtil.GetBillingPlan(planType),
    //        Price = totalPrice,
    //        AmountPaid = totalPrice,
    //        BalanceRemaining = 0,
    //        NextPaymentDueAt = null,
    //        LastPaymentAt = DateTime.UtcNow,
    //        BillingStatus = BillingStatus.Settled,
    //        CreatedAt = DateTime.UtcNow
    //    };

    //    await _subscriptionBillingRepository.CreateAsync(subscriptionBilling);

    //    await CreateFeatureEntitlementsAsync(subscription.Id);

    //    _logger.LogInfo("Direct payment fulfilled for User {UserId}. Created Subscription {SubscriptionId}, TaxFilingCase {TaxFilingCaseId}",
    //        userId, subscription.Id, taxFilingCase.Id);
    //}


    public async Task FulfillTaxPlanSubscriptionPaymentAsync(
        Guid paymentSessionId,
        Guid userId,
        Guid? subscriptionId,
        Guid fmtClassId,
        PlanType planType,
        int taxYear,
        string? tin,
        int? installmentNumber,
        decimal serviceValue)
    {
        var fmtClass = await _fmtClassRepository.GetByIdAsync(fmtClassId);
        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: "Invalid pricing plan",
                logMessage: $"FMTClass {fmtClassId} not found during tax plan subscription fulfillment",
                errorCode: "FMT_CLASS_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (subscriptionId.HasValue)
        {
            await HandleExistingSubscriptionPayment(subscriptionId.Value, userId, fmtClass, planType, installmentNumber, serviceValue);
        }
        else
        {
            // create subscription, billing, and tax filing case
            await HandleNewSubscriptionPayment(paymentSessionId, userId, fmtClass, planType, taxYear, tin, installmentNumber, serviceValue);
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
                userMessage: "Subscription not found",
                logMessage: $"Subscription {subscriptionId} not found during fulfillment",
                errorCode: "SUBSCRIPTION_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        // Verify ownership
        if (subscription.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Subscription not found",
                logMessage: $"Subscription {subscriptionId} does not belong to user {userId}",
                errorCode: "SUBSCRIPTION_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        // Get or create subscription billing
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

        var totalPrice = planType == PlanType.PayOnce
            ? fmtClass.CostForPayOnce
            : fmtClass.CostForFourInstallment;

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

        _logger.LogInfo("Subscription {SubscriptionId} upgraded successfully. Status: Active, PlanType: {PlanType}, ServiceValue: {ServiceValue}",
            subscription.Id, planType, serviceValue);
    }

    private async Task HandleInstallmentPayment(
        Subscription subscription,
        SubscriptionBilling? existingBilling,
        int installmentNumber,
        decimal serviceValue)
    {
        if (existingBilling == null)
        {
            _logger.LogWarning("No billing record found for installment payment on subscription {SubscriptionId}",
                subscription.Id);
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

    private async Task HandleNewSubscriptionPayment(
        Guid paymentSessionId,
        Guid userId,
        FMTClass fmtClass,
        PlanType planType,
        int taxYear,
        string? tin,
        int? installmentNumber,
        decimal serviceValue)
    {
        // Idempotency check - verify no duplicate subscription exists
        var existingSubscription = await _subscriptionRepository.GetActiveSubscriptionByUserIdAndTaxYearAsync(userId, taxYear);
        if (existingSubscription != null)
        {
            _logger.LogWarning("User {UserId} already has active subscription for year {TaxYear}. Skipping creation (idempotency).",
                userId, taxYear);
            return;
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
            TIN = tin ?? string.Empty,
            CreatedAt = DateTime.UtcNow
        };

        await _taxFilingCaseRepository.CreateAsync(taxFilingCase);

        // Create subscription billing
        // serviceValue = the service value being fulfilled (per-installment amount)
        // This is what we track in billing, not the actual cash paid
        var totalPrice = planType == PlanType.PayOnce
            ? fmtClass.CostForPayOnce
            : fmtClass.CostForFourInstallment;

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

        // Create feature entitlements
        await CreateFeatureEntitlementsAsync(subscription.Id);

        _logger.LogInfo("New tax plan subscription fulfilled for User {UserId}. Subscription: {SubscriptionId}, TaxFilingCase: {TaxFilingCaseId}, TaxYear: {TaxYear}, ServiceValue: {ServiceValue}",
            userId, subscription.Id, taxFilingCase.Id, taxYear, serviceValue);
    }

    private async Task<string> GenerateTaxFilingReferenceAsync(int taxYear, string className)
    {
        var sequentialNumber = await _taxFilingCaseRepository.GetNextSequentialNumberForTaxYearAsync(taxYear);
        var classPrefix = className.ToUpper().Replace(" ", "").Substring(0, Math.Min(3, className.Length));
        return $"FMTNG{classPrefix}{taxYear}{sequentialNumber:D6}";
    }

    private async Task CreateFeatureEntitlementsAsync(Guid subscriptionId)
    {
        var bookkeepingUploadEntitlement = new FeatureEntitlement
        {
            Id = UUID.CreateVersion7(),
            SubscriptionId = subscriptionId,
            FeatureKey = FeatureKey.BookkeepingUpload,
            IsEnabled = true,
            UsageLimit = null,
            CreatedAt = DateTime.UtcNow
        };

        await _featureEntitlementRepository.CreateAsync(bookkeepingUploadEntitlement);

        _logger.LogInfo("Created feature entitlements for Subscription {SubscriptionId}", subscriptionId);
    }
}
