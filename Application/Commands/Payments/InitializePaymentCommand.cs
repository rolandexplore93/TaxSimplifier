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

    /// <summary>
    /// Business or company name — required for PIT_Business/CIT_Company packages.
    /// </summary>
    [MaxLength(200)]
    public string? BusinessName { get; set; }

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

        RuleFor(x => x.BusinessName)
            .MaximumLength(200).WithMessage("Business name cannot exceed 200 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.BusinessName));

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
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IPaymentProviderFactory _paymentProviderFactory;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;
    private readonly PaymentSettings _paymentSettings;
    private readonly IPaymentCalculationService _paymentCalculationService;

    public InitializePaymentCommandHandler(
        IServiceIntentRepository serviceIntentRepository,
        IPaymentSessionRepository paymentSessionRepository,
        IFMTClassRepository fmtClassRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IPaymentProviderFactory paymentProviderFactory,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService,
        IOptions<PaymentSettings> paymentSettings,
        IPaymentCalculationService paymentCalculationService)
    {
        _serviceIntentRepository = serviceIntentRepository;
        _paymentSessionRepository = paymentSessionRepository;
        _fmtClassRepository = fmtClassRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _paymentProviderFactory = paymentProviderFactory;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
        _paymentSettings = paymentSettings.Value;
        _paymentCalculationService = paymentCalculationService;
    }

    public async Task<InitializePaymentResult> Handle(InitializePaymentCommand request, CancellationToken cancellationToken)
    {
        request.BusinessName = request.BusinessName?.Trim();

        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "InitializePayment: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.Unauthorized);

        var serviceIntent = await _serviceIntentRepository.GetByIdAsync(request.ServiceIntentId);
        if (serviceIntent == null)
        {
            throw new DomainException(
                userMessage: "Service intent not found",
                logMessage: $"InitializePayment: ServiceIntent {request.ServiceIntentId} not found",
                errorCode: ErrorCodes.ServiceIntentNotFound,
                statusCode: StatusCodes.NotFound);
        }

        if (serviceIntent.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to service intent",
                logMessage: $"User {userId} attempted to access ServiceIntent {request.ServiceIntentId} owned by {serviceIntent.UserId}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }

        if (serviceIntent.Status != ServiceIntentStatus.Pending)
        {
            throw new DomainException(
                userMessage: "Service intent has already been processed. Please contact support.",
                logMessage: $"ServiceIntent {request.ServiceIntentId} status is {serviceIntent.Status}",
                errorCode: ErrorCodes.ServiceIntentAlreadyProcessed,
                statusCode: StatusCodes.BadRequest);
        }

        if (serviceIntent.ServiceType != ServiceType.TaxReturns)
        {
            throw new DomainException(
                userMessage: "Payment for this service type is not yet supported",
                logMessage: $"ServiceType {serviceIntent.ServiceType} payment not implemented",
                errorCode: ErrorCodes.ServiceTypeNotSupported,
                statusCode: StatusCodes.BadRequest);
        }

        // 28/01/26 Ignore this check. PS: If user triggers continue payment on activating their account and the payment got interrupted or cancelled by the user, this status will definitely be on initialized or failed.
        // They should be allowed to re-initiate payment unless they trigger the abandon service intent call.
        //var existingPaymentSession = await _paymentSessionRepository.GetPendingByServiceIntentIdAsync(request.ServiceIntentId);
        //if (existingPaymentSession != null)
        //{
        //    _logger.LogInfo("Returning existing payment session for ServiceIntent {ServiceIntentId}", request.ServiceIntentId);
        //    return new InitializePaymentResult
        //    {
        //        PaymentReference = existingPaymentSession.PaymentReference,
        //        AuthorizationUrl = $"https://checkout.paystack.com/{existingPaymentSession.ProviderReference}",
        //        AccessCode = existingPaymentSession.ProviderReference ?? string.Empty,
        //        PaymentSessionId = existingPaymentSession.Id
        //    };
        //}

        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync((TaxReturnsPackageKey)serviceIntent.SelectedPackage);
        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: "Invalid pricing plan",
                logMessage: $"FMTClass not found for package key {serviceIntent.SelectedPackage}",
                errorCode: ErrorCodes.FmtClassNotFound,
                statusCode: StatusCodes.NotFound);
        }

        // Validate no duplicate tax plan exists BEFORE payment initialization
        var taxYear = serviceIntent.CreatedAt.Year;
        var categoryGroup = DomainUtil.GetTaxCategoryGroup((int)fmtClass.TaxReturnsPackageKey);

        // Use request.BusinessName as override, otherwise fall back to serviceIntent.BusinessName
        var businessName = !string.IsNullOrWhiteSpace(request.BusinessName)
            ? request.BusinessName
            : serviceIntent.BusinessName;

        // Business/Company categories require a BusinessName
        if (categoryGroup != TaxCategoryName.PIT_Individuals && string.IsNullOrWhiteSpace(businessName))
        {
            throw new DomainException(
                userMessage: "Business name is required for this tax category",
                logMessage: $"InitializePayment: BusinessName missing for category {categoryGroup}, ServiceIntent {request.ServiceIntentId}",
                errorCode: ErrorCodes.BusinessNameRequired,
                statusCode: StatusCodes.BadRequest);
        }

        var validationResult = await _taxFilingCaseRepository.ValidateNewTaxPlanAsync(userId, taxYear, businessName, categoryGroup);

        if (!validationResult.IsValid)
        {
            throw new DomainException(
                userMessage: validationResult.ErrorMessage!,
                logMessage: $"Tax plan validation failed for user {userId}: {validationResult.ErrorCode}",
                errorCode: validationResult.ErrorCode,
                statusCode: StatusCodes.Conflict);
        }

        var totalPrice = DomainUtil.GetTotalPrice(fmtClass, serviceIntent.PlanType);
        var subtotalAmount = _paymentCalculationService.CalculatePerInstallmentAmount(totalPrice, serviceIntent.PlanType);

        var couponResult = await _paymentCalculationService.ValidateAndCalculateDiscountAsync(
            request.CouponCode,
            subtotalAmount,
            userId,
            serviceIntent.ServiceType);

        if (!couponResult.IsValid)
        {
            throw new DomainException(
                couponResult.ErrorMessage!,
                $"Coupon validation failed: {couponResult.ErrorCode}",
                couponResult.ErrorCode,
                StatusCodes.BadRequest);
        }

        var breakdown = _paymentCalculationService.CalculatePaymentBreakdown(
            subtotalAmount,
            couponResult.DiscountAmount,
            _paymentSettings.VATRate);

        if (breakdown.FinalAmount < MinimumAmountNGN)
        {
            throw new DomainException(
                userMessage: $"Minimum payment amount is {MinimumAmountNGN:N2} NGN",
                logMessage: $"Payment amount {breakdown.FinalAmount} is below minimum {MinimumAmountNGN}",
                errorCode: ErrorCodes.PaymentAmountBelowMinimum,
                statusCode: StatusCodes.BadRequest);
        }

        var paymentReference = _paymentCalculationService.GeneratePaymentReference();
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
        _logger.LogInfo("Payment session created: {PaymentReference} for user {UserId}", paymentReference, userId);

        var provider = _paymentProviderFactory.GetProvider(paymentSession.ProviderChannel);
        var metadata = new Dictionary<string, string>
        {
            { "service_intent_id", serviceIntent.Id.ToString() },
            { "user_id", userId.ToString() },
            { "payment_session_id", paymentSession.Id.ToString() },
            { "business_name", businessName ?? string.Empty }
        };

        var initializationResponse = await provider.InitializePaymentAsync(
            userContext.Email ?? string.Empty,
            breakdown.FinalAmount,
            Currency,
            paymentReference,
            callbackUrl,
            metadata);

        if (!initializationResponse.Success)
        {
            paymentSession.PaymentStatus = PaymentStatus.Failed;
            paymentSession.ErrorMessage = "Failed to initialize with payment provider";
            await _paymentSessionRepository.UpdateAsync(paymentSession);
            throw new DomainException("Failed to initialize payment. Please try again", $"Payment provider failed to initialize payment for reference {paymentReference}", ErrorCodes.PaymentInitializationFailed, StatusCodes.InternalServerError);
        }

        await _auditService.LogAsync(
            AuditActionTags.PAYMENT_INITIATED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            $"Payment initiated: {paymentReference}, Amount: {breakdown.FinalAmount} {Currency}",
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
}
