using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Application.Queries.Payments;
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
using System.Text.Json.Serialization;

namespace Application.Commands.Payments;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.Payments)]
public class InitializeVATRemittancePaymentCommand : IRequest<InitializePaymentResult>
{
    public Guid TaxFilingCaseId { get; set; }
    public int TaxYear { get; set; }
    /// <summary>
    /// The type of VAT remittance payment: Single, Bundle, or Overdue.
    /// For Overdue, specify the months in <see cref="OverdueMonths"/>.
    /// </summary>
    public VATRemittancePaymentType PaymentType { get; set; }
    /// <summary>
    /// For Overdue payment type only — the month numbers (1–12) the user wants to pay for.
    /// Must all be genuinely overdue months.
    /// </summary>
    public List<int>? OverdueMonths { get; set; }
    public string? CouponCode { get; set; }
    [JsonIgnore]
    public Guid UserId { get; set; }
}

public class InitializeVATRemittancePaymentCommandValidator : AbstractValidator<InitializeVATRemittancePaymentCommand>
{
    public InitializeVATRemittancePaymentCommandValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty().WithMessage("TaxFilingCaseId is required");

        RuleFor(x => x.TaxYear)
            .InclusiveBetween(2020, 2100).WithMessage("TaxYear must be between 2020 and 2100");

        RuleFor(x => x.PaymentType)
            .IsInEnum().WithMessage("Invalid payment type");

        // Overdue months required when PaymentType is Overdue
        RuleFor(x => x.OverdueMonths)
            .NotEmpty().WithMessage("At least one overdue month must be specified for Overdue payment type")
            .When(x => x.PaymentType == VATRemittancePaymentType.Overdue);

        // Validate month values when provided
        RuleForEach(x => x.OverdueMonths)
            .InclusiveBetween(1, 12).WithMessage("Month numbers must be between 1 and 12")
            .When(x => x.OverdueMonths != null && x.OverdueMonths.Count > 0);

        RuleFor(x => x.CouponCode)
            .MaximumLength(50).WithMessage("Coupon code cannot exceed 50 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.CouponCode));
    }
}

public class InitializeVATRemittancePaymentCommandHandler : IRequestHandler<InitializeVATRemittancePaymentCommand, InitializePaymentResult>
{
    private readonly IVATRemittanceRepository _vatRemittanceRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IPaymentSessionRepository _paymentSessionRepository;
    private readonly IPaymentProviderFactory _paymentProviderFactory;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPaymentCalculationService _paymentCalculationService;
    private readonly IParameterRepository _parameterRepository;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;
    private readonly PaymentSettings _paymentSettings;

    public InitializeVATRemittancePaymentCommandHandler(
        IVATRemittanceRepository vatRemittanceRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IPaymentSessionRepository paymentSessionRepository,
        IPaymentProviderFactory paymentProviderFactory,
        ICurrentUserService currentUserService,
        IPaymentCalculationService paymentCalculationService,
        IParameterRepository parameterRepository,
        ILoggerManager logger,
        IAuditService auditService,
        IOptions<PaymentSettings> paymentSettings)
    {
        _vatRemittanceRepository = vatRemittanceRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _paymentSessionRepository = paymentSessionRepository;
        _paymentProviderFactory = paymentProviderFactory;
        _currentUserService = currentUserService;
        _paymentCalculationService = paymentCalculationService;
        _parameterRepository = parameterRepository;
        _logger = logger;
        _auditService = auditService;
        _paymentSettings = paymentSettings.Value;
    }

    public async Task<InitializePaymentResult> Handle(InitializeVATRemittancePaymentCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        if (userContext?.UserId == null || string.IsNullOrWhiteSpace(userContext.Email))
            throw new DomainException(UserMessages.Unauthenticated, "InitializeVATRemittancePayment: UserContext is null", ErrorCodes.UnauthorizedAccess, StatusCodes.Unauthorized);

        var userId = userContext.UserId.Value;
        var email = userContext.Email;

        var taxCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxCase == null)
            throw new DomainException(UserMessages.TaxFilingCaseNotFound, $"User {userId}: TaxFilingCase {request.TaxFilingCaseId} not found", ErrorCodes.ResourceNotFound, StatusCodes.NotFound);

        if (taxCase.UserId != userId)
            throw new DomainException(UserMessages.Forbidden, $"User {userId}: attempted to access TaxFilingCase {request.TaxFilingCaseId} not owned by them", ErrorCodes.UnauthorizedAccess, StatusCodes.Forbidden);

        var allRemittances = (await _vatRemittanceRepository.GetByTaxFilingCaseAndYearAsync(request.TaxFilingCaseId, request.TaxYear, cancellationToken))
            .OrderBy(r => r.VatMonth)
            .ToList();

        if (allRemittances.Count == 0)
            throw new DomainException("No VAT remittance records found for this tax year", $"User {userId}: No remittance rows for TaxFilingCase {request.TaxFilingCaseId} year {request.TaxYear}", ErrorCodes.ResourceNotFound, StatusCodes.NotFound);

        var today = DateTime.UtcNow;

        List<VATRemittance> selectedMonths;
        PaymentForService paymentForService;

        switch (request.PaymentType)
        {
            case VATRemittancePaymentType.Single:
                selectedMonths = ResolveSingleMonths(allRemittances, today);
                paymentForService = DomainUtil.GetVATRemittanceSinglePaymentForService(selectedMonths[0].VatMonth);
                break;

            case VATRemittancePaymentType.Bundle:
                selectedMonths = ResolveBundleMonths(allRemittances, today);
                paymentForService = PaymentForService.VATRemittanceBundle;
                break;

            case VATRemittancePaymentType.Overdue:
                selectedMonths = ResolveOverdueMonths(allRemittances, today, request.OverdueMonths!);
                paymentForService = PaymentForService.VATRemittanceOverdue;
                break;

            default:
                throw new DomainException("Invalid payment type", $"Unknown VATRemittancePaymentType: {request.PaymentType}", ErrorCodes.ValidationFailed, StatusCodes.BadRequest);
        }

        var priceKey = request.PaymentType switch
        {
            VATRemittancePaymentType.Single  => "VATSinglePricePerMonth",
            VATRemittancePaymentType.Bundle  => "VATBundlePricePerMonth",
            VATRemittancePaymentType.Overdue => "VATOverduePricePerMonth",
            _                                => "VATSinglePricePerMonth"
        };
        var category    = "TaxReturns";
        var subCategory = "VATRemittance";
        var pricePerMonth = await _parameterRepository.GetDecimalAsync(category, subCategory, priceKey, cancellationToken);

        var subtotal = pricePerMonth * selectedMonths.Count;

        var couponResult = await _paymentCalculationService.ValidateAndCalculateDiscountAsync(request.CouponCode, subtotal, userId, ServiceType.VATRemittance);

        if (!couponResult.IsValid)
            throw new DomainException(couponResult.ErrorMessage!, $"Coupon validation failed: {couponResult.ErrorCode}", couponResult.ErrorCode, StatusCodes.BadRequest);

        var breakdown = _paymentCalculationService.CalculatePaymentBreakdown(subtotal, couponResult.DiscountAmount, _paymentSettings.VATRate);

        if (breakdown.FinalAmount < _paymentSettings.MinimumAmount)
            throw new DomainException($"Minimum payment amount is {_paymentSettings.MinimumAmount:N2} {_paymentSettings.Currency}", "Payment below minimum", ErrorCodes.PaymentAmountBelowMinimum, StatusCodes.BadRequest);

        var paymentReference = _paymentCalculationService.GeneratePaymentReference();
        var callbackUrl = $"{_paymentSettings.CallbackUrl}?reference={paymentReference}";

        var monthsCsv = string.Join(",", selectedMonths.Select(m => m.VatMonth));

        var paymentSession = new PaymentSession
        {
            Id = UUID.CreateVersion7(),
            PaymentReference = paymentReference,
            UserId = userId,
            PaymentForService = paymentForService,
            ServiceType = ServiceType.VATRemittance,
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
                { "user_id", userId.ToString() },
                { "payment_session_id", paymentSession.Id.ToString() },
                { "tax_filing_case_id", request.TaxFilingCaseId.ToString() },
                { "tax_year", request.TaxYear.ToString() },
                { "payment_type", request.PaymentType.ToString() },
                { "months", monthsCsv }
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
            userId,
            userContext.Email,
            userContext.Roles,
            userContext.IpAddress,
            null,
            null,
            $"VAT remittance payment initiated: {paymentReference}, Months: {monthsCsv}, Amount: {breakdown.FinalAmount} {_paymentSettings.Currency}",
            AuditSeverity.Information);

        _logger.LogInfo("User {UserId}: VAT remittance payment initialized: {PaymentReference}, Months: {Months}", userId, paymentReference, monthsCsv);

        return new InitializePaymentResult
        {
            PaymentReference = paymentReference,
            AuthorizationUrl = initializationResponse.AuthorizationUrl,
            AccessCode = initializationResponse.AccessCode,
            PaymentSessionId = paymentSession.Id
        };
    }

    // Private eligibility resolution helpers 

    private static List<VATRemittance> ResolveSingleMonths(List<VATRemittance> all, DateTime today)
    {
        var first = all.FirstOrDefault(r => r.VATRemittanceStatus == VATRemittanceStatus.NotStarted && today <= r.FMTProcessingCutOff);

        if (first == null)
            throw new DomainException("No eligible month available for single month remittance payment", "ResolveSingle: no eligible current/future month", ErrorCodes.InvalidOperation, StatusCodes.BadRequest);

        return new List<VATRemittance> { first };
    }

    private static List<VATRemittance> ResolveBundleMonths(List<VATRemittance> all, DateTime today)
    {
        var eligible = all
            .Where(r => r.VATRemittanceStatus == VATRemittanceStatus.NotStarted && today <= r.FMTProcessingCutOff)
            .ToList();

        if (eligible.Count < 2)
            throw new DomainException("At least 2 eligible consecutive months are required for a bundle payment", $"ResolveBundle: only {eligible.Count} eligible month(s)", ErrorCodes.InvalidOperation, StatusCodes.BadRequest);

        return eligible;
    }

    private static List<VATRemittance> ResolveOverdueMonths(List<VATRemittance> all, DateTime today, List<int> requestedMonths)
    {
        var overdueSet = all
            .Where(r => r.VATRemittanceStatus == VATRemittanceStatus.NotStarted && today > r.FMTProcessingCutOff)
            .ToDictionary(r => r.VatMonth);

        var selected = new List<VATRemittance>();
        var invalid = new List<int>();

        foreach (var month in requestedMonths.Distinct())
        {
            if (overdueSet.TryGetValue(month, out var remittance))
                selected.Add(remittance);
            else
                invalid.Add(month);
        }

        if (invalid.Count > 0)
            throw new DomainException( $"The following months are not eligible as overdue: {string.Join(", ", invalid)}", $"ResolveOverdue: invalid months {string.Join(",", invalid)}", ErrorCodes.InvalidOperation,  StatusCodes.BadRequest);

        if (selected.Count == 0)
            throw new DomainException("No valid overdue months were specified", "ResolveOverdue: empty selection", ErrorCodes.InvalidOperation, StatusCodes.BadRequest);

        return selected.OrderBy(r => r.VatMonth).ToList();
    }
}
