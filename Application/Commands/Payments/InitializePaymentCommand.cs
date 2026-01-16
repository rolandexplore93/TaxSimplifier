using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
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
using Application.Settings;

namespace Application.Commands.Payments;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.Payments)]
public class InitializePaymentCommand : IRequest<InitializePaymentResult>
{
    [Required]
    public Guid ServiceIntentId { get; set; }

    public string? CouponCode { get; set; }

    [JsonIgnore]
    public Guid UserId { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class InitializePaymentResult
{
    public string PaymentReference { get; set; }
    public string AuthorizationUrl { get; set; }
    public string AccessCode { get; set; }
    public Guid PaymentSessionId { get; set; }
}

public class InitializePaymentCommandValidator : AbstractValidator<InitializePaymentCommand>
{
    public InitializePaymentCommandValidator()
    {
        RuleFor(x => x.ServiceIntentId)
        .NotEmpty().WithMessage("Service intent ID is required");

        RuleFor(x => x.CouponCode)
            .MaximumLength(50)
            .When(x => !string.IsNullOrWhiteSpace(x.CouponCode))
            .WithMessage("Coupon code cannot exceed 50 characters");
    }
}

public class InitializePaymentCommandHandler : IRequestHandler<InitializePaymentCommand, InitializePaymentResult>
{
    private const decimal MinimumAmountNGN = 50m;
    private const string Currency = "NGN";

    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly IPaymentSessionRepository _paymentSessionRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly IPaymentProviderFactory _paymentProviderFactory;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;
    private readonly PaymentSettings _paymentSettings;
    private readonly ICouponCodeRepository _couponCodeRepository;

    public InitializePaymentCommandHandler(
        IServiceIntentRepository serviceIntentRepository,
        IPaymentSessionRepository paymentSessionRepository,
        IFMTClassRepository fmtClassRepository,
        IPaymentProviderFactory paymentProviderFactory,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService,
        IOptions<PaymentSettings> paymentSettings,
        ICouponCodeRepository couponCodeRepository)
    {
        _serviceIntentRepository = serviceIntentRepository;
        _paymentSessionRepository = paymentSessionRepository;
        _fmtClassRepository = fmtClassRepository;
        _paymentProviderFactory = paymentProviderFactory;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
        _paymentSettings = paymentSettings.Value;
        _couponCodeRepository = couponCodeRepository;
    }

    public async Task<InitializePaymentResult> Handle(InitializePaymentCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "InitializePayment: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var serviceIntent = await _serviceIntentRepository.GetByIdAsync(request.ServiceIntentId);
        if (serviceIntent == null)
        {
            throw new DomainException(
                userMessage: "Service intent not found",
                logMessage: $"InitializePayment: ServiceIntent {request.ServiceIntentId} not found",
                errorCode: "SERVICE_INTENT_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (serviceIntent.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to service intent",
                logMessage: $"User {userId} attempted to access ServiceIntent {request.ServiceIntentId} owned by {serviceIntent.UserId}",
                errorCode: "UNAUTHORIZED_ACCESS",
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        if (serviceIntent.Status != ServiceIntentStatus.Pending)
        {
            throw new DomainException(
                userMessage: "Service intent has already been processed",
                logMessage: $"ServiceIntent {request.ServiceIntentId} status is {serviceIntent.Status}",
                errorCode: "SERVICE_INTENT_ALREADY_PROCESSED",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        if (serviceIntent.ServiceType != ServiceType.TaxReturns)
        {
            throw new DomainException(
                userMessage: "Payment for this service type is not yet supported",
                logMessage: $"ServiceType {serviceIntent.ServiceType} payment not implemented",
                errorCode: "SERVICE_TYPE_NOT_SUPPORTED",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        var existingSession = await _paymentSessionRepository.GetPendingByServiceIntentIdAsync(request.ServiceIntentId);
        if (existingSession != null)
        {
            _logger.LogInfo("Returning existing payment session for ServiceIntent {ServiceIntentId}", request.ServiceIntentId);
            return new InitializePaymentResult
            {
                PaymentReference = existingSession.PaymentReference,
                AuthorizationUrl = $"https://checkout.paystack.com/{existingSession.ProviderReference}",
                AccessCode = existingSession.ProviderReference ?? string.Empty,
                PaymentSessionId = existingSession.Id
            };
        }

        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync((TaxReturnsPackageKey)serviceIntent.SelectedPackage);
        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: "Invalid pricing plan",
                logMessage: $"FMTClass not found for package key {serviceIntent.SelectedPackage}",
                errorCode: "FMT_CLASS_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        var subtotalAmount = serviceIntent.PlanType switch
        {
            PlanType.PayOnce => fmtClass.CostForPayOnce,
            PlanType.FourInstallments => fmtClass.CostForFourInstallment,
            _ => throw new DomainException("Unsupported plan type", "Unsupported plan", "PLAN_TYPE_NOT_SUPPORTED", StatusCodes.BadRequestExceptionCode)
        };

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

            if (coupon.ApplicableService != serviceIntent.ServiceType)
            {
                throw new DomainException(
                    userMessage: "Coupon is not applicable to this service",
                    logMessage: $"Coupon {couponCode} not applicable for service {serviceIntent.ServiceType}",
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

        // Determine correct PaymentForService and InstallmentNumber
        var installmentNumber = DomainUtil.GetInstallmentNumber(serviceIntent.PlanType, 0);
        var paymentForService = serviceIntent.ServiceType == ServiceType.TaxReturns
            ? DomainUtil.GetTaxReturnsPaymentForService(serviceIntent.PlanType, null, installmentNumber)
            : DomainUtil.GetPaymentForServiceByType(serviceIntent.ServiceType);

        var paymentSession = new PaymentSession
        {
            Id = UUID.CreateVersion7(),
            PaymentReference = paymentReference,
            UserId = userId,
            PaymentForService = paymentForService,
            ServiceType = serviceIntent.ServiceType,
            ServiceIntentId = serviceIntent.Id,
            PaymentDate = DateTime.UtcNow,
            ProviderChannel = ProviderChannel.Paystack,
            PlanType = serviceIntent.PlanType,
            InstallmentNumber = installmentNumber,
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
        _logger.LogInfo("Payment session created: {PaymentReference} for user {UserId}", paymentReference, userId);

        var provider = _paymentProviderFactory.GetProvider(paymentSession.ProviderChannel);
        var metadata = new Dictionary<string, string>
        {
            { "service_intent_id", serviceIntent.Id.ToString() },
            { "user_id", userId.ToString() },
            { "payment_session_id", paymentSession.Id.ToString() }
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
            $"Payment initiated: {paymentReference}, Amount: {finalAmount} {Currency}",
            AuditSeverity.Information);

        _logger.LogInfo("Payment initialized successfully: {PaymentReference}", paymentReference);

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
