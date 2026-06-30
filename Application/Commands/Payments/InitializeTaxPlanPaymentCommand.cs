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
using Domain.Helpers;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Payments;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.Payments)]
public class InitializeTaxPlanPaymentCommand : IRequest<InitializePaymentResult>
{
    //[Required]
    public TaxReturnsPackageKey? PackageKey { get; set; }

    //[Required]
    public PlanType? PlanType { get; set; }

    public string? CouponCode { get; set; }

    /// <summary>
    /// Optional subscription id when paying for an existing subscription (upgrade or installment)
    /// </summary>
    public Guid? SubscriptionId { get; set; }

    /// <summary>
    /// Business or company name — required when activating a new PIT_Business/CIT_Company subscription.
    /// </summary>
    [MaxLength(200)]
    public string? BusinessName { get; set; }

    //[Required]
    [Range(2020, 2100)]
    public int? TaxYear { get; set; }
}

public class InitializeTaxPlanPaymentCommandValidator : AbstractValidator<InitializeTaxPlanPaymentCommand>
{
    public InitializeTaxPlanPaymentCommandValidator()
    {
        // When SubscriptionId is provided, assume caller targets an existing subscription
        // and skip validation for new-subscription fields. Otherwise validate required fields.
        RuleFor(x => x.PackageKey)
            .NotNull()
            .When(x => !x.SubscriptionId.HasValue)
            .WithMessage("Package Key is required when creating a new subscription")
            .DependentRules(() =>
            {
                RuleFor(x => x.PackageKey).IsInEnum().WithMessage("Invalid package key");
            });

        RuleFor(x => x.PlanType)
            .NotNull()
            .When(x => !x.SubscriptionId.HasValue)
            .WithMessage("Plan Type is required when creating a new subscription")
            .DependentRules(() =>
            {
                RuleFor(x => x.PlanType).IsInEnum().WithMessage("Invalid plan type");
                RuleFor(x => x.PlanType).NotEqual(PlanType.FreeTrial).WithMessage("Free trial tax plan does not require payment. Contact support for assistance.");
            });

        RuleFor(x => x.TaxYear)
            .NotNull()
            .When(x => !x.SubscriptionId.HasValue)
            .WithMessage("Tax year is required when creating a new subscription")
            .DependentRules(() =>
            {
                RuleFor(x => x.TaxYear).InclusiveBetween(2020, 2100).WithMessage("Tax year must be between 2020 and 2100");
            });

        RuleFor(x => x.BusinessName)
            .NotEmpty().WithMessage("Business name is required for this tax category")
            .When(x => !x.SubscriptionId.HasValue && x.PackageKey.HasValue && (int)x.PackageKey >= 2000);

        RuleFor(x => x.BusinessName)
            .MaximumLength(200).WithMessage("Business name cannot exceed 200 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.BusinessName));
    }
}

public class InitializeTaxPlanPaymentCommandHandler : IRequestHandler<InitializeTaxPlanPaymentCommand, InitializePaymentResult>
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ISubscriptionBillingRepository _subscriptionBillingRepository;
    private readonly IPaymentSessionRepository _paymentSessionRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly IPaymentProviderFactory _paymentProviderFactory;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;
    private readonly PaymentSettings _paymentSettings;
    private readonly IPaymentCalculationService _paymentCalculationService;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;

    public InitializeTaxPlanPaymentCommandHandler(
        ISubscriptionRepository subscriptionRepository,
        ISubscriptionBillingRepository subscriptionBillingRepository,
        IPaymentSessionRepository paymentSessionRepository,
        IFMTClassRepository fmtClassRepository,
        IPaymentProviderFactory paymentProviderFactory,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService,
        IOptions<PaymentSettings> paymentSettings,
        IPaymentCalculationService paymentCalculationService,
        ITaxFilingCaseRepository taxFilingCaseRepository)
    {
        _subscriptionRepository = subscriptionRepository;
        _subscriptionBillingRepository = subscriptionBillingRepository;
        _paymentSessionRepository = paymentSessionRepository;
        _fmtClassRepository = fmtClassRepository;
        _paymentProviderFactory = paymentProviderFactory;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
        _paymentSettings = paymentSettings.Value;
        _paymentCalculationService = paymentCalculationService;
        _taxFilingCaseRepository = taxFilingCaseRepository;
    }

    public async Task<InitializePaymentResult> Handle(InitializeTaxPlanPaymentCommand request, CancellationToken cancellationToken)
    {
        request.BusinessName = request.BusinessName?.Trim();

        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        if (userContext == null || userContext.UserId == null || string.IsNullOrWhiteSpace(userContext.Email))
        {
            throw new DomainException(
                userMessage: UserMessages.Unauthenticated,
                logMessage: "InitializeTaxPlanPayment: User context or UserId or Email is null",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.Unauthorized);
        }
        var userId = userContext.UserId.Value;
        var email = userContext.Email;

        if (request.SubscriptionId.HasValue)
        {
            // Handle existing subscription payment (upgrade, next installment, or upgraded fee)
            var subscription = await _subscriptionRepository.GetByIdAsync(request.SubscriptionId.Value);
            if (subscription == null || subscription.UserId != userId)
            {
                throw new DomainException(
                    userMessage: UserMessages.SubscriptionNotFound,
                    logMessage: $"Subscription {request.SubscriptionId} not found for user {userId}",
                    errorCode: ErrorCodes.ResourceNotFound,
                    statusCode: StatusCodes.NotFound);
            }

            return await HandleExistingSubscriptionPayment(subscription, request, userId, email);
        }
        else
        {
            // Handle new subscription activation
            return await HandleNewSubscriptionActivation(request, userId, email);
        }
    }

    private async Task<InitializePaymentResult> HandleExistingSubscriptionPayment(Subscription subscription, InitializeTaxPlanPaymentCommand request, Guid userId, string email)
    {
        if (subscription.SubscriptionStatus == SubscriptionStatus.FreeTrial || subscription.SubscriptionStatus == SubscriptionStatus.Paused_FreeTrialExpired || subscription.SubscriptionStatus == SubscriptionStatus.Paused_PlanUpgradeRequired)
        {
            // Upgrade from free trial or plan upgrade required
            return await InitializePaymentForUpgrade(subscription, email, request);
        }
        else if (subscription.PlanType == PlanType.FourInstallments && (subscription.SubscriptionStatus == SubscriptionStatus.Active || subscription.SubscriptionStatus == SubscriptionStatus.Paused_PaymentDue))
        {
            // Pay next installment
            return await InitializePaymentForNextInstallment(subscription, email, request);
        }
        else if (subscription.PlanType == PlanType.PayOnce)
        {
            throw new DomainException(
                userMessage: "Subscription already paid in full",
                logMessage: $"Attempt to pay for already paid subscription {subscription.Id}",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: StatusCodes.BadRequest);
        }
        else
        {
            throw new DomainException(
                userMessage: "Unsupported subscription type",
                logMessage: $"Unsupported subscription type for subscription {subscription.Id}",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: StatusCodes.BadRequest);
        }
    }

    private async Task<InitializePaymentResult> HandleNewSubscriptionActivation(InitializeTaxPlanPaymentCommand request, Guid userId, string email)
    {
        // Validate no duplicate tax plan exists BEFORE payment initialization
        // Rules:
        // - PIT_INDIVIDUAL: Max 1 per user per year
        // - PIT_BUSINESS/CIT_COMPANY: Multiple allowed, but each BusinessName must be unique per year
        var categoryGroup = DomainUtil.GetTaxCategoryGroup((int)request.PackageKey!);
        var validationResult = await _taxFilingCaseRepository.ValidateNewTaxPlanAsync(userId, (int)request.TaxYear!, request.BusinessName, categoryGroup);

        if (!validationResult.IsValid)
        {
            throw new DomainException(
                userMessage: validationResult.ErrorMessage!,
                logMessage: $"Tax plan validation failed for user {userId}: {validationResult.ErrorCode}",
                errorCode: validationResult.ErrorCode,
                statusCode: StatusCodes.Conflict);
        }

        return await InitializePaymentForNewSubscription(request, userId, email);
    }
    private async Task<InitializePaymentResult> InitializePaymentForNewSubscription(InitializeTaxPlanPaymentCommand request, Guid userId, string email)
    {
        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync(request.PackageKey!.Value);
        if (fmtClass == null)
            throw new DomainException("Pricing plan not found", "FMTClass missing", ErrorCodes.ResourceNotFound, StatusCodes.NotFound);

        var totalPrice = DomainUtil.GetTotalPrice(fmtClass, request.PlanType!.Value);
        var subtotal = _paymentCalculationService.CalculatePerInstallmentAmount(totalPrice, request.PlanType!.Value);

        var installmentNumber = DomainUtil.GetInstallmentNumber(request.PlanType!.Value, 0);
        return await CreatePaymentSession(userId, null, email, request, subtotal, null, installmentNumber, fmtClass.Id);
    }

    private async Task<InitializePaymentResult> InitializePaymentForUpgrade(Subscription subscription, string email, InitializeTaxPlanPaymentCommand request)
    {
        var fmtClass = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
        if (fmtClass == null)
            throw new DomainException("Pricing plan not found", "FMTClass missing", ErrorCodes.ResourceNotFound, StatusCodes.NotFound);

        var totalPrice = DomainUtil.GetTotalPrice(fmtClass, request.PlanType!.Value);
        var subtotal = _paymentCalculationService.CalculatePerInstallmentAmount(totalPrice, request.PlanType!.Value);

        // if tax year is not provided on request, use subscription tax year
        if (!request.TaxYear.HasValue)
        {
            request.TaxYear = subscription.TaxYear;
        }

        // Apply coupon, VAT and create payment session
        // Upgrade: pass subscription status for TaxReturnsPlanUpgrade detection, installment 1 for installment plans
        var installmentNumber = DomainUtil.GetInstallmentNumber(request.PlanType!.Value, 0);
        return await CreatePaymentSession(subscription.UserId, subscription.Id, email, request, subtotal, subscription.SubscriptionStatus, installmentNumber, fmtClass.Id);
    }

    private async Task<InitializePaymentResult> InitializePaymentForNextInstallment(Subscription subscription, string email, InitializeTaxPlanPaymentCommand request)
    {

        var billing = await _subscriptionBillingRepository.GetBySubscriptionIdAsync(subscription.Id);
        if (billing == null)
        {
            throw new DomainException(
                "No billing record found for this subscription",
                $"Billing record missing for subscription {subscription.Id}",
                ErrorCodes.ResourceNotFound,
                StatusCodes.NotFound);
        }

        // Validate BillingStatus is OnTrack or PastDue (eligible for installment payment)
        if (billing.BillingStatus != BillingStatus.OnTrack && billing.BillingStatus != BillingStatus.PastDue)
        {
            throw new DomainException(
                "This subscription does not have any pending installments",
                $"Billing status is {billing.BillingStatus}, not eligible for installment payment",
                ErrorCodes.InvalidOperation,
                StatusCodes.BadRequest);
        }

        // If BalanceRemaining <= 0, all installments are paid
        if (billing.BalanceRemaining <= 0)
        {
            throw new DomainException(
                "All installments for this subscription have been paid",
                $"Balance remaining is {billing.BalanceRemaining} for subscription {subscription.Id}",
                ErrorCodes.InvalidOperation,
                StatusCodes.BadRequest);
        }

        var fmtClass = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
        if (fmtClass == null)
            throw new DomainException("Pricing plan not found", "FMTClass missing", ErrorCodes.ResourceNotFound, StatusCodes.NotFound);

        // Calculate per-installment amount
        var nextInstallmentAmount = DomainUtil.CalculateNextInstallmentAmount(billing.Price, billing.BalanceRemaining, subscription.PlanType);

        // Derive the next installment number from SubscriptionBilling.AmountPaid — the only
        // value that is updated on actual fulfillment (webhook), not on session creation.
        // Using PaymentSession rows (even filtered by status) is unreliable because:
        //   - Multiple abandoned Initialized sessions can exist for the same installment
        //   - A COUNT would over-count; a MAX would skip numbers if the user opens the
        //     checkout page for installment N+1 before completing installment N.
        // AmountPaid ÷ PerInstallmentAmount gives the exact count of fulfilled installments.
        var perInstallmentAmount = DomainUtil.CalculateNextInstallmentAmount(billing.Price, billing.Price, subscription.PlanType);
        var fulfilledCount = perInstallmentAmount > 0 ? (int)Math.Round(billing.AmountPaid / perInstallmentAmount) : 0;
        var installmentNumber = DomainUtil.GetInstallmentNumber(subscription.PlanType, fulfilledCount);

        // Create payment session for next due billing
        return await CreatePaymentSession(subscription.UserId, subscription.Id, email, new InitializeTaxPlanPaymentCommand
        {
            PackageKey = fmtClass.TaxReturnsPackageKey,
            PlanType = subscription.PlanType,
            CouponCode = request.CouponCode,
            TaxYear = subscription.TaxYear
        }, nextInstallmentAmount, subscription.SubscriptionStatus, installmentNumber, fmtClass.Id);
    }

    

    private async Task<InitializePaymentResult> CreatePaymentSession(
        Guid userId,
        Guid? subscriptionId,
        string email,
        InitializeTaxPlanPaymentCommand request,
        decimal subtotalAmount,
        SubscriptionStatus? subscriptionStatus,
        int? installmentNumber,
        Guid fmtClassId)
    {
        var couponResult = await _paymentCalculationService.ValidateAndCalculateDiscountAsync(
            request.CouponCode,
            subtotalAmount,
            userId,
            ServiceType.TaxReturns);

        if (!couponResult.IsValid)
        {
            throw new DomainException(
                couponResult.ErrorMessage!,
                $"Coupon validation failed: {couponResult.ErrorCode}",
                couponResult.ErrorCode,
                StatusCodes.BadRequest);
        }

        // Calculate payment breakdown
        var breakdown = _paymentCalculationService.CalculatePaymentBreakdown(
            subtotalAmount,
            couponResult.DiscountAmount,
            _paymentSettings.VATRate);

        if (breakdown.FinalAmount < _paymentSettings.MinimumAmount)
        {
            throw new DomainException(
                $"Minimum payment amount is {_paymentSettings.MinimumAmount:N2} {_paymentSettings.Currency}",
                "Payment below minimum",
                ErrorCodes.PaymentAmountBelowMinimum,
                StatusCodes.BadRequest);
        }

        var paymentReference = _paymentCalculationService.GeneratePaymentReference();
        var callbackUrl = $"{_paymentSettings.CallbackUrl}?reference={paymentReference}";

        var paymentForService = DomainUtil.GetTaxReturnsPaymentForService(
            request.PlanType!.Value,
            subscriptionStatus,
            installmentNumber);

        var paymentSession = new PaymentSession
        {
            Id = UUID.CreateVersion7(),
            PaymentReference = paymentReference,
            UserId = userId,
            PaymentForService = paymentForService,
            ServiceType = ServiceType.TaxReturns,
            ServiceIntentId = null,
            SubscriptionId = subscriptionId,
            PaymentDate = DateTime.UtcNow,
            ProviderChannel = _paymentSettings.GetDefaultProviderChannel(),
            PlanType = request.PlanType!.Value,
            InstallmentNumber = installmentNumber,
            ExpectedAmount = breakdown.ExpectedAmount,
            DiscountAmount = breakdown.DiscountAmount,
            SubtotalAmount = breakdown.SubtotalAmount,
            VATAmount = breakdown.VATAmount,
            VATRate = breakdown.VATRate,
            FinalAmount = breakdown.FinalAmount,
            CouponCode = couponResult.NormalizedCouponCode,
            PaymentStatus = PaymentStatus.Initialized,
            Currency = _paymentSettings.Currency,
            CreatedAt = DateTime.UtcNow
        };

        await _paymentSessionRepository.CreateAsync(paymentSession);

        var provider = _paymentProviderFactory.GetProvider(paymentSession.ProviderChannel);
        var initializationResponse = await provider.InitializePaymentAsync(
            email,
            breakdown.FinalAmount,
            _paymentSettings.Currency,
            paymentReference,
            callbackUrl,
            new Dictionary<string, string>
            {
                { "user_id", userId.ToString() },
                { "payment_session_id", paymentSession.Id.ToString() },
                { "subscription_id", subscriptionId.HasValue ? subscriptionId.Value.ToString() : string.Empty },
                { "fmt_class_id", fmtClassId.ToString() },
                { "tax_returns_package_key", request.PackageKey.HasValue ? ((int)request.PackageKey.Value).ToString() : string.Empty },
                { "plan_type", request.PlanType.HasValue ? ((int)request.PlanType.Value).ToString() : string.Empty },
                { "tax_year", request.TaxYear.HasValue ? request.TaxYear.Value.ToString() : string.Empty },
                { "business_name", request.BusinessName ?? string.Empty }
            });

        if (!initializationResponse.Success)
        {
            paymentSession.PaymentStatus = PaymentStatus.Failed;
            paymentSession.ErrorMessage = "Failed to initialize with payment provider";
            await _paymentSessionRepository.UpdateAsync(paymentSession);
            throw new DomainException("Failed to initialize payment. Please try again", $"Payment provider failed to initialize payment for reference {paymentReference}", ErrorCodes.OperationFailed, StatusCodes.InternalServerError);
        }

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.PAYMENT_INITIATED,
            userId: userId,
            userEmail: email,
            requestPayload: new { paymentSession.PaymentReference, paymentSession.PaymentForService, paymentSession.PlanType, paymentSession.FinalAmount, paymentSession.Currency },
            severity: AuditSeverity.Information);

        return new InitializePaymentResult
        {
            PaymentReference = paymentReference,
            AuthorizationUrl = initializationResponse.AuthorizationUrl,
            AccessCode = initializationResponse.AccessCode,
            PaymentSessionId = paymentSession.Id
        };
    }
}
