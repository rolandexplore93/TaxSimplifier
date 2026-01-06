using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;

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

        var subscriptionBilling = new SubscriptionBilling
        {
            Id = UUID.CreateVersion7(),
            SubscriptionId = subscription.Id,
            BillingPlan = serviceIntent.PlanType == PlanType.PayOnce ? BillingPlan.Annual : BillingPlan.Installment,
            Price = totalPrice,
            AmountPaid = totalPrice,
            BalanceRemaining = 0,
            NextPaymentDueAt = null,
            LastPaymentAt = DateTime.UtcNow,
            BillingStatus = BillingStatus.OnTrack,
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

    public async Task FulfillDirectTaxPlanPaymentAsync(Guid paymentSessionId, Guid userId, Guid fmtClassId, PlanType planType, int taxYear)
    {
        var fmtClass = await _fmtClassRepository.GetByIdAsync(fmtClassId);
        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: "Invalid pricing plan",
                logMessage: $"FMTClass {fmtClassId} not found during direct fulfillment",
                errorCode: "FMT_CLASS_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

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
            PlanType = planType,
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

        var totalPrice = planType == PlanType.PayOnce
            ? fmtClass.CostForPayOnce
            : fmtClass.CostForFourInstallment;

        var subscriptionBilling = new SubscriptionBilling
        {
            Id = UUID.CreateVersion7(),
            SubscriptionId = subscription.Id,
            BillingPlan = planType == PlanType.PayOnce ? BillingPlan.Annual : BillingPlan.Installment,
            Price = totalPrice,
            AmountPaid = totalPrice,
            BalanceRemaining = 0,
            NextPaymentDueAt = null,
            LastPaymentAt = DateTime.UtcNow,
            BillingStatus = BillingStatus.OnTrack,
            CreatedAt = DateTime.UtcNow
        };

        await _subscriptionBillingRepository.CreateAsync(subscriptionBilling);

        await CreateFeatureEntitlementsAsync(subscription.Id);

        _logger.LogInfo("Direct payment fulfilled for User {UserId}. Created Subscription {SubscriptionId}, TaxFilingCase {TaxFilingCaseId}",
            userId, subscription.Id, taxFilingCase.Id);
    }

    private async Task<string> GenerateTaxFilingReferenceAsync(int taxYear, string className)
    {
        var sequentialNumber = await _taxFilingCaseRepository.GetNextSequentialNumberForTaxYearAsync(taxYear);
        var classPrefix = className.ToUpper().Replace(" ", "").Substring(0, Math.Min(3, className.Length));
        return $"A1-{classPrefix}{taxYear}-{sequentialNumber:D6}";
    }

    private async Task CreateFeatureEntitlementsAsync(Guid subscriptionId)
    {
        var documentUploadEntitlement = new FeatureEntitlement
        {
            Id = UUID.CreateVersion7(),
            SubscriptionId = subscriptionId,
            FeatureKey = FeatureKey.DocumentUpload,
            IsEnabled = true,
            UsageLimit = null,
            CreatedAt = DateTime.UtcNow
        };

        await _featureEntitlementRepository.CreateAsync(documentUploadEntitlement);

        _logger.LogInfo("Created feature entitlements for Subscription {SubscriptionId}", subscriptionId);
    }
}
