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
using System.Globalization;

namespace Application.Commands.Payments;

[Authorize(AuthorizationMethod.Activate, AuthorizationResource.TPC)]
public class InitializeTaxProfileActivationPaymentCommand : IRequest<InitializePaymentResult>
{
    public List<Guid> TaxFilingCaseIds { get; set; } = [];
    public string? CouponCode { get; set; }
}

public class InitializeTaxProfileActivationPaymentCommandValidator : AbstractValidator<InitializeTaxProfileActivationPaymentCommand>
{
    public InitializeTaxProfileActivationPaymentCommandValidator()
    {
        RuleFor(x => x.TaxFilingCaseIds)
            .NotEmpty().WithMessage("At least one tax profile must be selected")
            .Must(ids => ids.Count <= 50).WithMessage("A maximum of 50 tax profiles can be activated at once");

        RuleForEach(x => x.TaxFilingCaseIds)
            .NotEmpty().WithMessage("Tax profile id cannot be empty");

        RuleFor(x => x.CouponCode)
            .MaximumLength(50).WithMessage("Coupon code cannot exceed 50 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.CouponCode));
    }
}

public class InitializeTaxProfileActivationPaymentCommandHandler : IRequestHandler<InitializeTaxProfileActivationPaymentCommand, InitializePaymentResult>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IPaymentSessionRepository _paymentSessionRepository;
    private readonly IPaymentProviderFactory _paymentProviderFactory;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPaymentCalculationService _paymentCalculationService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;
    private readonly PaymentSettings _paymentSettings;

    public InitializeTaxProfileActivationPaymentCommandHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IPaymentSessionRepository paymentSessionRepository,
        IPaymentProviderFactory paymentProviderFactory,
        ICurrentUserService currentUserService,
        IPaymentCalculationService paymentCalculationService,
        ILoggerManager logger,
        IAuditService auditService,
        IOptions<PaymentSettings> paymentSettings)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _paymentSessionRepository = paymentSessionRepository;
        _paymentProviderFactory = paymentProviderFactory;
        _currentUserService = currentUserService;
        _paymentCalculationService = paymentCalculationService;
        _logger = logger;
        _auditService = auditService;
        _paymentSettings = paymentSettings.Value;
    }

    public async Task<InitializePaymentResult> Handle(InitializeTaxProfileActivationPaymentCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        if (userContext?.UserId == null || string.IsNullOrWhiteSpace(userContext.Email))
            throw new DomainException(UserMessages.Unauthenticated, "InitializeTaxProfileActivationPayment: UserContext is null", ErrorCodes.UnauthorizedAccess, StatusCodes.Unauthorized);

        var tpnUserId = userContext.UserId.Value;
        var email = userContext.Email;
        var requestedIds = request.TaxFilingCaseIds.Distinct().ToList();
        var fetchedCases = (await _taxFilingCaseRepository.GetByIdsAsync(requestedIds, cancellationToken)).ToList();

        var notEligible = fetchedCases.Where(c => !TaxFilingCaseRules.IsAwaitingActivation(c)).Select(c => c.InternalReferenceNo).ToList();
        if (notEligible.Count > 0)
            throw new DomainException(
                userMessage: $"Only include tax profiles awaiting activation. These tax profiles are not eligible: {string.Join(", ", notEligible)}",
                logMessage: $"TaxProfileActivation: TPN {tpnUserId} requested non-InActive tax profiles: {string.Join(",", notEligible)}",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: StatusCodes.BadRequest);

        var pricePerProfile = _paymentSettings.TaxProfileActivationPrice;
        var subtotal = pricePerProfile * fetchedCases.Count;

        var couponResult = await _paymentCalculationService.ValidateAndCalculateDiscountAsync(request.CouponCode, subtotal, tpnUserId, ServiceType.TaxReturns);
        if (!couponResult.IsValid)
            throw new DomainException(couponResult.ErrorMessage!, $"Coupon validation failed: {couponResult.ErrorCode}", couponResult.ErrorCode, StatusCodes.BadRequest);

        var breakdown = _paymentCalculationService.CalculatePaymentBreakdown(subtotal, couponResult.DiscountAmount, _paymentSettings.VATRate);
        if (breakdown.FinalAmount < _paymentSettings.MinimumAmount)
            throw new DomainException($"Minimum payment amount is {_paymentSettings.MinimumAmount:N2} {_paymentSettings.Currency}", "Payment below minimum", ErrorCodes.PaymentAmountBelowMinimum, StatusCodes.BadRequest);

        var paymentReference = _paymentCalculationService.GeneratePaymentReference();
        var callbackUrl = $"{_paymentSettings.CallbackUrl}?reference={paymentReference}";
        var caseIdsCsv = string.Join(",", fetchedCases.Select(c => c.Id));

        var paymentSession = new PaymentSession
        {
            Id = UUID.CreateVersion7(),
            PaymentReference = paymentReference,
            UserId = tpnUserId,
            PaymentForService = PaymentForService.TaxProfileActivation,
            ServiceType = ServiceType.TaxReturns,
            ServiceIntentId = null,
            SubscriptionId = null,
            PaymentDate = DateTime.UtcNow,
            ProviderChannel = _paymentSettings.GetDefaultProviderChannel(),
            PlanType = PlanType.PayOnce,
            InstallmentNumber = null,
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
                { "user_id", tpnUserId.ToString() },
                { "payment_session_id", paymentSession.Id.ToString() },
                { "tax_filing_case_ids", caseIdsCsv },
                { "price_per_profile", pricePerProfile.ToString(CultureInfo.InvariantCulture) }
            });

        if (!initializationResponse.Success)
        {
            paymentSession.PaymentStatus = PaymentStatus.Failed;
            paymentSession.ErrorMessage = "Failed to initialize with payment provider";
            await _paymentSessionRepository.UpdateAsync(paymentSession);
            throw new DomainException("Failed to initialize payment. Please try again", $"Payment provider failed for reference {paymentReference}", ErrorCodes.OperationFailed, StatusCodes.InternalServerError);
        }

        await _auditService.LogAsync(
            AuditActionTags.PAYMENT_INITIATED,
            tpnUserId,
            userContext.Email,
            userContext.Roles,
            userContext.IpAddress,
            null,
            null,
            $"Payment reference: {paymentReference}, Tax Profiles count: {fetchedCases.Count}, Amount: {_paymentSettings.Currency}{breakdown.FinalAmount}",
            AuditSeverity.Information);

        _logger.LogInfo("TPN {UserId}: Tax profile activation payment initialized: {PaymentReference}, Profiles: {Count}", tpnUserId, paymentReference, fetchedCases.Count);

        return new InitializePaymentResult
        {
            PaymentReference = paymentReference,
            AuthorizationUrl = initializationResponse.AuthorizationUrl,
            AccessCode = initializationResponse.AccessCode,
            PaymentSessionId = paymentSession.Id
        };
    }
}
