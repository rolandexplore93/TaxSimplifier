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
    /// TIN is required when activating a new subscription (not required when SubscriptionId is provided)
    /// </summary>
    [MaxLength(20)]
    public string? TIN { get; set; }

    //[Required]
    [Range(2020, 2100)]
    public int? TaxYear { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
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
            .WithMessage("PackageKey is required when creating a new subscription")
            .DependentRules(() =>
            {
                RuleFor(x => x.PackageKey).IsInEnum().WithMessage("Invalid package key");
            });

        RuleFor(x => x.PlanType)
            .NotNull()
            .When(x => !x.SubscriptionId.HasValue)
            .WithMessage("PlanType is required when creating a new subscription")
            .DependentRules(() =>
            {
                RuleFor(x => x.PlanType).IsInEnum().WithMessage("Invalid plan type");
                RuleFor(x => x.PlanType).NotEqual(PlanType.FreeTrial).WithMessage("Free trial does not require payment initialization. Use the free trial activation endpoint.");
            });

        RuleFor(x => x.TaxYear)
            .NotNull()
            .When(x => !x.SubscriptionId.HasValue)
            .WithMessage("Tax year is required when creating a new subscription")
            .DependentRules(() =>
            {
                RuleFor(x => x.TaxYear).InclusiveBetween(2020, 2100).WithMessage("Tax year must be between 2020 and 2100");
            });

        RuleFor(x => x.TIN)
            .NotEmpty()
            .When(x => !x.SubscriptionId.HasValue)
            .WithMessage("TIN is required when creating a new subscription")
            .DependentRules(() =>
            {
                RuleFor(x => x.TIN).Matches("^[0-9]{8,20}$").WithMessage("TIN must be 8-20 digits when creating a new subscription");
            });
    }
}

public class InitializeTaxPlanPaymentCommandHandler : IRequestHandler<InitializeTaxPlanPaymentCommand, InitializePaymentResult>
{
    private const decimal MinimumAmountNGN = 50m;
    private const string Currency = "NGN";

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
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        if (userContext == null || userContext.UserId == null || string.IsNullOrWhiteSpace(userContext.Email))
        {
            throw new DomainException(
                userMessage: "Please login to perform this action",
                logMessage: "InitializeTaxPlanPayment: User context or UserId or Email is null",
                errorCode: ErrorCodes.AuthUserNotFound,
                statusCode: StatusCodes.UnauthorizedExceptionCode);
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
                    userMessage: "Subscription not found",
                    logMessage: $"Subscription {request.SubscriptionId} not found for user {userId}",
                    errorCode: ErrorCodes.SubscriptionNotFound,
                    statusCode: StatusCodes.NotFoundExceptionCode);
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
            return await InitializePaymentForNextInstallment(subscription, email);
        }
        else if (subscription.PlanType == PlanType.PayOnce)
        {
            throw new DomainException(
                userMessage: "Subscription already paid in full",
                logMessage: $"Attempt to pay for already paid subscription {subscription.Id}",
                errorCode: ErrorCodes.SubscriptionAlreadyPaid,
                statusCode: StatusCodes.BadRequestExceptionCode);
        }
        else
        {
            throw new DomainException(
                userMessage: "Unsupported subscription type",
                logMessage: $"Unsupported subscription type for subscription {subscription.Id}",
                errorCode: ErrorCodes.UnsupportedSubscriptionType,
                statusCode: StatusCodes.BadRequestExceptionCode);
        }
    }

    private async Task<InitializePaymentResult> HandleNewSubscriptionActivation(InitializeTaxPlanPaymentCommand request, Guid userId, string email)
    {
        // Validate TIN is provided for new subscriptions
        if (string.IsNullOrWhiteSpace(request.TIN))
        {
            throw new DomainException(
                userMessage: "TIN is required for new subscriptions",
                logMessage: "TIN is missing for new subscription activation",
                errorCode: ErrorCodes.TinRequired,
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        // Validate no duplicate tax plan exists BEFORE payment initialization
        // Rules:
        // - PIT_INDIVIDUAL: Max 1 per user per year
        // - PIT_BUSINESS/CIT_COMPANY: Multiple allowed, but each TIN must be unique
        var categoryGroup = DomainUtil.GetTaxCategoryGroup((int)request.PackageKey!);
        var validationResult = await _taxFilingCaseRepository.ValidateNewTaxPlanAsync(userId, (int)request.TaxYear!, request.TIN, categoryGroup);

        if (!validationResult.IsValid)
        {
            throw new DomainException(
                userMessage: validationResult.ErrorMessage!,
                logMessage: $"Tax plan validation failed for user {userId}: {validationResult.ErrorCode}",
                errorCode: validationResult.ErrorCode,
                statusCode: StatusCodes.ConflictExceptionCode);
        }

        return await InitializePaymentForNewSubscription(request, userId, email);
    }
    private async Task<InitializePaymentResult> InitializePaymentForNewSubscription(InitializeTaxPlanPaymentCommand request, Guid userId, string email)
    {
        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync(request.PackageKey!.Value);
        if (fmtClass == null)
            throw new DomainException("Pricing plan not found", "FMTClass missing", ErrorCodes.FmtClassNotFound, StatusCodes.NotFoundExceptionCode);

        var totalPrice = DomainUtil.GetTotalPrice(fmtClass, request.PlanType!.Value);
        var subtotal = _paymentCalculationService.CalculatePerInstallmentAmount(totalPrice, request.PlanType!.Value);

        var installmentNumber = DomainUtil.GetInstallmentNumber(request.PlanType!.Value, 0);
        return await CreatePaymentSession(userId, null, email, request, subtotal, null, installmentNumber, fmtClass.Id);
    }

    private async Task<InitializePaymentResult> InitializePaymentForUpgrade(Subscription subscription, string email, InitializeTaxPlanPaymentCommand request)
    {
        var fmtClass = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
        if (fmtClass == null)
            throw new DomainException("Pricing plan not found", "FMTClass missing", ErrorCodes.FmtClassNotFound, StatusCodes.NotFoundExceptionCode);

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

    private async Task<InitializePaymentResult> InitializePaymentForNextInstallment(Subscription subscription, string email)
    {

        var billing = await _subscriptionBillingRepository.GetBySubscriptionIdAsync(subscription.Id);
        if (billing == null)
        {
            throw new DomainException(
                "No billing record found for this subscription",
                $"Billing record missing for subscription {subscription.Id}",
                ErrorCodes.BillingNotFound,
                StatusCodes.NotFoundExceptionCode);
        }

        // Validate BillingStatus is OnTrack or PastDue (eligible for installment payment)
        if (billing.BillingStatus != BillingStatus.OnTrack && billing.BillingStatus != BillingStatus.PastDue)
        {
            throw new DomainException(
                "This subscription does not have any pending installments",
                $"Billing status is {billing.BillingStatus}, not eligible for installment payment",
                ErrorCodes.BillingStatusInvalid,
                StatusCodes.BadRequestExceptionCode);
        }

        // If BalanceRemaining <= 0, all installments are paid
        if (billing.BalanceRemaining <= 0)
        {
            throw new DomainException(
                "All installments for this subscription have been paid",
                $"Balance remaining is {billing.BalanceRemaining} for subscription {subscription.Id}",
                ErrorCodes.NoBalanceRemaining,
                StatusCodes.BadRequestExceptionCode);
        }

        var fmtClass = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
        if (fmtClass == null)
            throw new DomainException("Pricing plan not found", "FMTClass missing", ErrorCodes.FmtClassNotFound, StatusCodes.NotFoundExceptionCode);

        // Calculate per-installment amount
        var totalInstallments = DomainUtil.GetTotalInstallments(subscription.PlanType);
        var perInstallmentAmount = Math.Round(billing.Price / totalInstallments, 2);

        // This handles the last installment which may be less than per-installment if there's rounding
        var nextInstallmentAmount = Math.Min(perInstallmentAmount, billing.BalanceRemaining);

        // Get paid installment count to determine next installment number
        var paidInstallmentCount = await _paymentSessionRepository.GetPaidInstallmentCountAsync(subscription.Id);
        var installmentNumber = DomainUtil.GetInstallmentNumber(subscription.PlanType, paidInstallmentCount);

        // Create payment session for next due billing
        return await CreatePaymentSession(subscription.UserId, subscription.Id, email, new InitializeTaxPlanPaymentCommand
        {
            PackageKey = fmtClass.TaxReturnsPackageKey,
            PlanType = subscription.PlanType,
            CouponCode = null,
            TaxYear = subscription.TaxYear,
            TIN = null,
            IpAddress = null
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
                StatusCodes.BadRequestExceptionCode);
        }

        // Calculate payment breakdown
        var breakdown = _paymentCalculationService.CalculatePaymentBreakdown(
            subtotalAmount,
            couponResult.DiscountAmount,
            _paymentSettings.VATRate);

        if (breakdown.FinalAmount < MinimumAmountNGN)
        {
            throw new DomainException(
                $"Minimum payment amount is {MinimumAmountNGN:N2} NGN",
                "Payment below minimum",
                ErrorCodes.PaymentAmountBelowMinimum,
                StatusCodes.BadRequestExceptionCode);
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
            ProviderChannel = ProviderChannel.Paystack,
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
            Currency = Currency,
            CreatedAt = DateTime.UtcNow
        };

        await _paymentSessionRepository.CreateAsync(paymentSession);

        var provider = _paymentProviderFactory.GetProvider(paymentSession.ProviderChannel);
        var initializationResponse = await provider.InitializePaymentAsync(
            email,
            breakdown.FinalAmount,
            Currency,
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
                { "tin", request.TIN ?? string.Empty }
            });

        if (!initializationResponse.Success)
        {
            paymentSession.PaymentStatus = PaymentStatus.Failed;
            paymentSession.ErrorMessage = "Failed to initialize with payment provider";
            await _paymentSessionRepository.UpdateAsync(paymentSession);
            throw new DomainException("Failed to initialize payment. Please try again", $"Payment provider failed to initialize payment for reference {paymentReference}", ErrorCodes.PaymentInitializationFailed, StatusCodes.InternalServerErrorExceptionCode);
        }

        return new InitializePaymentResult
        {
            PaymentReference = paymentReference,
            AuthorizationUrl = initializationResponse.AuthorizationUrl,
            AccessCode = initializationResponse.AccessCode,
            PaymentSessionId = paymentSession.Id
        };
    }
}
