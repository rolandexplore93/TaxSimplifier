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
    private readonly ICouponCodeRepository _couponCodeRepository;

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
        ICouponCodeRepository couponCodeRepository)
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
        _couponCodeRepository = couponCodeRepository;
    }

    public async Task<InitializePaymentResult> Handle(InitializeTaxPlanPaymentCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        if (userContext == null || userContext.UserId == null || string.IsNullOrWhiteSpace(userContext.Email))
        {
            throw new DomainException(
                userMessage: "User not authenticated",
                logMessage: "InitializeTaxPlanPayment: User context or UserId or Email is null",
                errorCode: "AUTH_USER_NOT_FOUND",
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
                    errorCode: "SUBSCRIPTION_NOT_FOUND",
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
        if (subscription.SubscriptionStatus == SubscriptionStatus.FreeTrial || subscription.SubscriptionStatus == SubscriptionStatus.Paused_PlanUpgradeRequired)
        {
            // Upgrade from free trial or plan upgrade required
            return await InitializePaymentForUpgrade(subscription, email, request);
        }
        else if (subscription.PlanType == PlanType.FourInstallments)
        {
            // Pay next installment
            return await InitializePaymentForNextInstallment(subscription, email);
        }
        else if (subscription.PlanType == PlanType.PayOnce)
        {
            throw new DomainException(
                userMessage: "Subscription already paid in full",
                logMessage: $"Attempt to pay for already paid subscription {subscription.Id}",
                errorCode: "SUBSCRIPTION_ALREADY_PAID",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }
        else
        {
            throw new DomainException(
                userMessage: "Unsupported subscription type",
                logMessage: $"Unsupported subscription type for subscription {subscription.Id}",
                errorCode: "UNSUPPORTED_SUBSCRIPTION_TYPE",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }
    }

    private async Task<InitializePaymentResult> HandleNewSubscriptionActivation(InitializeTaxPlanPaymentCommand request, Guid userId, string email)
    {
        // Validate TIN and ensure subscription uniqueness
        if (string.IsNullOrWhiteSpace(request.TIN))
        {
            throw new DomainException(
                userMessage: "TIN is required for new subscriptions",
                logMessage: "TIN is missing for new subscription activation",
                errorCode: "TIN_REQUIRED",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        var existingSubscription = await _subscriptionRepository.GetActiveSubscriptionByUserIdYearAndTinAsync(userId, request.TaxYear!.Value, request.TIN);
        if (existingSubscription != null)
        {
            throw new DomainException(
                userMessage: "A subscription already exists for this TIN and tax year",
                logMessage: $"Duplicate subscription attempt for TIN {request.TIN} in year {request.TaxYear}",
                errorCode: "SUBSCRIPTION_ALREADY_EXISTS",
                statusCode: StatusCodes.ConflictExceptionCode);
        }

        // Proceed with payment initialization for new subscription
        return await InitializePaymentForNewSubscription(request, userId, email);
    }
    private async Task<InitializePaymentResult> InitializePaymentForNewSubscription(InitializeTaxPlanPaymentCommand request, Guid userId, string email)
    {
        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync(request.PackageKey!.Value);
        if (fmtClass == null)
            throw new DomainException("Pricing plan not found", "FMTClass missing", "FMT_CLASS_NOT_FOUND", StatusCodes.NotFoundExceptionCode);

        var totalInstallments = DomainUtil.GetTotalInstallments(request.PlanType!.Value);
        var subtotal = request.PlanType switch
        {
            PlanType.PayOnce => fmtClass.CostForPayOnce,
            // For installment plans, charge per-installment amount (total / number of installments)
            PlanType.TwoInstallments or PlanType.FourInstallments => Math.Round(fmtClass.CostForFourInstallment / totalInstallments, 2),
            _ => throw new DomainException("Unsupported plan type", "Unsupported plan", "PLAN_TYPE_NOT_SUPPORTED", StatusCodes.BadRequestExceptionCode)
        };

        // Create temporary subscription record? Here we only create payment session. Actual subscription created after successful payment.
        // New subscription: no subscription status, installment 1 for installment plans
        var installmentNumber = DomainUtil.GetInstallmentNumber(request.PlanType!.Value, 0);
        return await CreatePaymentSession(userId, null, email, request, subtotal, null, installmentNumber, fmtClass.Id);
    }

    private async Task<InitializePaymentResult> InitializePaymentForUpgrade(Subscription subscription, string email, InitializeTaxPlanPaymentCommand request)
    {
        var fmtClass = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
        if (fmtClass == null)
            throw new DomainException("Pricing plan not found", "FMTClass missing", "FMT_CLASS_NOT_FOUND", StatusCodes.NotFoundExceptionCode);

        var totalInstallments = DomainUtil.GetTotalInstallments(request.PlanType!.Value);
        var subtotal = request.PlanType switch
        {
            PlanType.PayOnce => fmtClass.CostForPayOnce,
            // For installment plans, charge per-installment amount (total / number of installments)
            PlanType.TwoInstallments or PlanType.FourInstallments => Math.Round(fmtClass.CostForFourInstallment / totalInstallments, 2),
            _ => throw new DomainException("Unsupported plan type for upgrade", "Unsupported plan", "PLAN_TYPE_NOT_SUPPORTED", StatusCodes.BadRequestExceptionCode)
        };

        // Apply coupon, VAT and create payment session same as new flow
        // Upgrade: pass subscription status for TaxReturnsPlanUpgrade detection, installment 1 for installment plans
        var installmentNumber = DomainUtil.GetInstallmentNumber(request.PlanType!.Value, 0);
        return await CreatePaymentSession(subscription.UserId, subscription.Id, email, request, subtotal, subscription.SubscriptionStatus, installmentNumber, fmtClass.Id);
    }

    private async Task<InitializePaymentResult> InitializePaymentForNextInstallment(Subscription subscription, string email)
    {
        var unpaidBillings = await _subscriptionBillingRepository.GetUnpaidBillingsAsync(subscription.Id);
        if (unpaidBillings == null || !unpaidBillings.Any())
        {
            throw new DomainException("No unpaid installments found for this subscription", "No unpaid billings", "NO_UNPAID_INSTALLMENTS", StatusCodes.BadRequestExceptionCode);
        }

        var fmtClass = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
        if (fmtClass == null)
            throw new DomainException("Pricing plan not found", "FMTClass missing", "FMT_CLASS_NOT_FOUND", StatusCodes.NotFoundExceptionCode);

        var totalInstallments = DomainUtil.GetTotalInstallments(subscription.PlanType);
        var perInstallment = Math.Round(fmtClass.CostForFourInstallment / totalInstallments, 2);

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
        }, perInstallment, subscription.SubscriptionStatus, installmentNumber, fmtClass.Id);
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
        // Coupon validation
        decimal discountAmount = 0m;
        string? couponCode = string.IsNullOrWhiteSpace(request.CouponCode) ? null : request.CouponCode.Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(couponCode))
        {
            var coupon = await _couponCodeRepository.GetByCodeAsync(couponCode);
            if (coupon == null || !coupon.IsActive)
            {
                throw new DomainException("Invalid or inactive coupon code", "Coupon invalid", "COUPON_INVALID", StatusCodes.BadRequestExceptionCode);
            }

            var now = DateTime.UtcNow;
            if (coupon.ValidFrom > now || coupon.ValidTo < now)
            {
                throw new DomainException("Coupon code is expired or not yet valid", "Coupon date invalid", "COUPON_EXPIRED_OR_NOT_YET_VALID", StatusCodes.BadRequestExceptionCode);
            }

            if (coupon.ApplicableService != ServiceType.TaxReturns)
            {
                throw new DomainException("Coupon is not applicable to this service", "Coupon not applicable", "COUPON_NOT_APPLICABLE", StatusCodes.BadRequestExceptionCode);
            }

            if (coupon.MaxUsage.HasValue && coupon.CurrentUsageCount >= coupon.MaxUsage.Value)
            {
                throw new DomainException("Coupon usage limit reached", "Coupon max usage reached", "COUPON_MAX_USAGE_REACHED", StatusCodes.BadRequestExceptionCode);
            }

            if (coupon.UsagePerUser.HasValue)
            {
                var userUsageCount = await _paymentSessionRepository.CountAsync(p => p.CouponCode == couponCode && p.UserId == userId);
                if (userUsageCount >= coupon.UsagePerUser.Value)
                {
                    throw new DomainException("You have exceeded the usage limit for this coupon", "Coupon per user exceeded", "COUPON_USAGE_PER_USER_EXCEEDED", StatusCodes.BadRequestExceptionCode);
                }
            }

            if (coupon.DiscountType == DiscountType.Percentage)
            {
                discountAmount = Math.Round(subtotalAmount * (coupon.DiscountValue / 100m), 2);
            }
            else
            {
                discountAmount = coupon.DiscountValue;
            }

            if (discountAmount > subtotalAmount) discountAmount = subtotalAmount;
        }

        var discountedSubtotal = subtotalAmount - discountAmount;
        var vatAmount = discountedSubtotal * (_paymentSettings.VATRate / 100);
        var finalAmount = discountedSubtotal + vatAmount;
        if (finalAmount < MinimumAmountNGN)
        {
            throw new DomainException($"Minimum payment amount is {MinimumAmountNGN:N2} NGN", "Payment below minimum", "PAYMENT_AMOUNT_BELOW_MINIMUM", StatusCodes.BadRequestExceptionCode);
        }

        var paymentReference = GeneratePaymentReference();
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
            SubtotalAmount = subtotalAmount,
            VATAmount = vatAmount,
            VATRate = _paymentSettings.VATRate,
            ExpectedAmount = subtotalAmount,
            CouponCode = couponCode,
            DiscountAmount = discountAmount,
            FinalAmount = finalAmount,
            PaymentStatus = PaymentStatus.Initialized,
            Currency = Currency,
            CreatedAt = DateTime.UtcNow
        };

        await _paymentSessionRepository.CreateAsync(paymentSession);

        var provider = _paymentProviderFactory.GetProvider(paymentSession.ProviderChannel);
        var initializationResponse = await provider.InitializePaymentAsync(
            email,
            finalAmount,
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
            throw new DomainException("Failed to initialize payment. Please try again", "Payment provider failed to initialize", "PAYMENT_INITIALIZATION_FAILED", StatusCodes.InternalServerErrorExceptionCode);
        }

        return new InitializePaymentResult
        {
            PaymentReference = paymentReference,
            AuthorizationUrl = initializationResponse.AuthorizationUrl,
            AccessCode = initializationResponse.AccessCode,
            PaymentSessionId = paymentSession.Id
        };
    }

    private string GeneratePaymentReference()
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var random = new Random().Next(1000, 9999);
        return $"PAY{timestamp}FMT{random}NG";
    }

}
