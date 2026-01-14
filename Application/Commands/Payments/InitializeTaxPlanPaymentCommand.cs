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
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Payments;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.Payments)]
public class InitializeTaxPlanPaymentCommand : IRequest<InitializePaymentResult>
{
    [Required]
    public TaxReturnsPackageKey PackageKey { get; set; }

    [Required]
    public PlanType PlanType { get; set; }

    public string? CouponCode { get; set; }

    [Required]
    [Range(2020, 2100)]
    public int TaxYear { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class InitializeTaxPlanPaymentCommandValidator : AbstractValidator<InitializeTaxPlanPaymentCommand>
{
    public InitializeTaxPlanPaymentCommandValidator()
    {
        RuleFor(x => x.PackageKey)
            .IsInEnum().WithMessage("Invalid package key");

        RuleFor(x => x.PlanType)
            .IsInEnum().WithMessage("Invalid plan type");

        RuleFor(x => x.PlanType)
            .NotEqual(PlanType.FreeTrial)
            .WithMessage("Free trial does not require payment initialization. Use the free trial activation endpoint.");

        RuleFor(x => x.TaxYear)
                .InclusiveBetween(2020, 2100).WithMessage("Tax year must be between 2020 and 2100");
    }
}

public class InitializeTaxPlanPaymentCommandHandler : IRequestHandler<InitializeTaxPlanPaymentCommand, InitializePaymentResult>
{
    private const decimal MinimumAmountNGN = 50m;
    private const string Currency = "NGN";

    private readonly ISubscriptionRepository _subscriptionRepository;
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
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "InitializeTaxPlanPayment: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var existingSubscription = await _subscriptionRepository.GetActiveSubscriptionByUserIdAndTaxYearAsync(userId, request.TaxYear);
        if (existingSubscription != null)
        {
            throw new DomainException(
                userMessage: $"You already have an active subscription for tax year {request.TaxYear}",
                logMessage: $"User {userId} already has subscription for year {request.TaxYear}",
                errorCode: "SUBSCRIPTION_ALREADY_EXISTS",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync(request.PackageKey);
        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: "Invalid pricing plan",
                logMessage: $"FMTClass not found for package key {request.PackageKey}",
                errorCode: "FMT_CLASS_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        var subtotalAmount = request.PlanType == PlanType.PayOnce
           ? fmtClass.CostForPayOnce
           : fmtClass.CostForFourInstallment;

        // Coupon validation and discount calculation
        decimal discountAmount = 0m;
        string? couponCode = string.IsNullOrWhiteSpace(request.CouponCode) ? null : request.CouponCode.Trim().ToUpperInvariant();

        if (!string.IsNullOrEmpty(couponCode))
        {
            var coupon = await _couponCodeRepository.GetByCodeAsync(couponCode, cancellationToken);
            if (coupon == null || !coupon.IsActive)
            {
                throw new DomainException(
                    userMessage: "Invalid or inactive coupon code",
                    logMessage: $"Coupon validation failed for code {couponCode}",
                    errorCode: "COUPON_INVALID",
                    statusCode: StatusCodes.BadRequestExceptionCode);
            }

            var now = DateTime.UtcNow;
            if (coupon.ValidFrom > now || coupon.ValidTo < now)
            {
                throw new DomainException(
                    userMessage: "Coupon code is expired or not yet valid",
                    logMessage: $"Coupon {couponCode} not in valid date range",
                    errorCode: "COUPON_EXPIRED_OR_NOT_YET_VALID",
                    statusCode: StatusCodes.BadRequestExceptionCode);
            }

            if (coupon.ApplicableService != ServiceType.TaxReturns)
            {
                throw new DomainException(
                    userMessage: "Coupon is not applicable to this service",
                    logMessage: $"Coupon {couponCode} not applicable for tax plan",
                    errorCode: "COUPON_NOT_APPLICABLE",
                    statusCode: StatusCodes.BadRequestExceptionCode);
            }

            if (coupon.MaxUsage.HasValue && coupon.CurrentUsageCount >= coupon.MaxUsage.Value)
            {
                throw new DomainException(
                    userMessage: "Coupon usage limit reached",
                    logMessage: $"Coupon {couponCode} reached max usage",
                    errorCode: "COUPON_MAX_USAGE_REACHED",
                    statusCode: StatusCodes.BadRequestExceptionCode);
            }

            if (coupon.UsagePerUser.HasValue)
            {
                var userUsageCount = await _paymentSessionRepository.CountAsync(p => p.CouponCode == couponCode && p.UserId == userId, cancellationToken);
                if (userUsageCount >= coupon.UsagePerUser.Value)
                {
                    throw new DomainException(
                        userMessage: "You have exceeded the usage limit for this coupon",
                        logMessage: $"User {userId} exceeded usage for coupon {couponCode}",
                        errorCode: "COUPON_USAGE_PER_USER_EXCEEDED",
                        statusCode: StatusCodes.BadRequestExceptionCode);
                }
            }

            // Calculate discount
            if (coupon.DiscountType == DiscountType.Percentage)
            {
                discountAmount = Math.Round(subtotalAmount * (coupon.DiscountValue / 100m), 2);
            }
            else
            {
                discountAmount = coupon.DiscountValue;
            }

            // Cap discount to subtotal
            if (discountAmount > subtotalAmount)
                discountAmount = subtotalAmount;

            // Note: do NOT increment usage here. Usage is finalized on successful payment webhook.
        }

        var discountedSubtotal = subtotalAmount - discountAmount;
        var vatAmount = discountedSubtotal * (_paymentSettings.VATRate / 100);
        var expectedAmount = subtotalAmount;
        var finalAmount = discountedSubtotal + vatAmount;

        if (finalAmount < MinimumAmountNGN)
        {
            throw new DomainException(
                userMessage: $"Minimum payment amount is {MinimumAmountNGN:N2} NGN",
                logMessage: $"Payment amount {finalAmount} is below minimum {MinimumAmountNGN}",
                errorCode: "PAYMENT_AMOUNT_BELOW_MINIMUM",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        var paymentReference = GeneratePaymentReference();
        var callbackUrl = $"{_paymentSettings.CallbackUrl}?reference={paymentReference}";

        var paymentSession = new PaymentSession
        {
            Id = UUID.CreateVersion7(),
            PaymentReference = paymentReference,
            UserId = userId,
            PaymentForService = PaymentForService.TaxReturnsComplete,
            ServiceType = ServiceType.TaxReturns,
            ServiceIntentId = null,
            PaymentDate = DateTime.UtcNow,
            ProviderChannel = ProviderChannel.Paystack,
            PlanType = request.PlanType,
            InstallmentNumber = null,
            SubtotalAmount = subtotalAmount,
            VATAmount = vatAmount,
            VATRate = _paymentSettings.VATRate,
            ExpectedAmount = expectedAmount,
            CouponCode = couponCode,
            DiscountAmount = discountAmount,
            FinalAmount = finalAmount,
            PaymentStatus = PaymentStatus.Initialized,
            Currency = Currency,
            CreatedAt = DateTime.UtcNow
        };

        await _paymentSessionRepository.CreateAsync(paymentSession);
        _logger.LogInfo("Direct tax plan payment session created: {PaymentReference} for user {UserId}", paymentReference, userId);

        var provider = _paymentProviderFactory.GetProvider(paymentSession.ProviderChannel);
        var metadata = new Dictionary<string, string>
        {
            { "user_id", userId.ToString() },
            { "payment_session_id", paymentSession.Id.ToString() },
            { "tax_returns_package_key", ((int)request.PackageKey).ToString() },
            { "plan_type", request.PlanType.ToString() },
            { "tax_year", request.TaxYear.ToString() }
        };

        var initializationResponse = await provider.InitializePaymentAsync(
            userContext.Email ?? string.Empty,
            finalAmount,
            Currency,
            paymentReference,
            callbackUrl,
            metadata);

        if (!initializationResponse.Success)
        {
            paymentSession.PaymentStatus = PaymentStatus.Failed;
            paymentSession.ErrorMessage = "Failed to initialize with payment provider";
            await _paymentSessionRepository.UpdateAsync(paymentSession);

            throw new DomainException(
                userMessage: "Failed to initialize payment. Please try again",
                logMessage: $"Payment provider failed to initialize payment for reference {paymentReference}",
                errorCode: "PAYMENT_INITIALIZATION_FAILED",
                statusCode: StatusCodes.InternalServerErrorExceptionCode);
        }

        paymentSession.ProviderReference = initializationResponse.ProviderReference;
        await _paymentSessionRepository.UpdateAsync(paymentSession);

        await _auditService.LogAsync(
            AuditActionTags.PAYMENT_INITIATED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            $"Direct tax plan payment initiated: {paymentReference}, Amount: {finalAmount} {Currency}, Plan: {fmtClass.PlanName}",
            AuditSeverity.Information);

        _logger.LogInfo("Direct tax plan payment initialized successfully: {PaymentReference}", paymentReference);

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
        return $"PAY-{timestamp}-{random}";
    }
}
