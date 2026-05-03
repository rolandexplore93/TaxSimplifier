using Application.DTOs.Payment;
using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;

namespace Application.Queries.Payments;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.Payments)]
public class GetVATRemittanceCheckoutSummaryQuery : IRequest<VATRemittanceCheckoutSummaryResult>
{
    public Guid TaxFilingCaseId { get; set; }

    /// <summary>The plan the user selected: Single, Bundle, or Overdue.</summary>
    public VATRemittancePaymentType PaymentType { get; set; }

    /// <summary>
    /// Required when PaymentType is Single — the month number (1–12) the user
    /// selected on the pricing page.
    /// </summary>
    public int? SelectedMonth { get; set; }

    /// <summary>
    /// Required when PaymentType is Bundle — the first month (1–12) of the
    /// range the user selected. Must be less than BundleEndMonth.
    /// </summary>
    public int? BundleStartMonth { get; set; }

    /// <summary>
    /// Required when PaymentType is Bundle — the last month (1–12) of the
    /// range the user selected. Must be greater than BundleStartMonth.
    /// </summary>
    public int? BundleEndMonth { get; set; }

    /// <summary>
    /// Required when PaymentType is Overdue — the specific month numbers (1–12) the
    /// user selected on the pricing page. Ignored for Single and Bundle.
    /// </summary>
    public List<int>? OverdueMonths { get; set; }
}

public class VATRemittanceCheckoutSummaryResult : CheckoutSummaryResult
{
    /// <summary>Month(s) being paid for.</summary>
    public List<VATRemittanceMonthPricingInfo> Months { get; set; } = [];

    /// <summary>Price per individual month before VAT.</summary>
    public decimal PricePerMonth { get; set; }

    /// <summary>Number of months included in this plan.</summary>
    public int MonthCount { get; set; }
}

public class GetVATRemittanceCheckoutSummaryQueryValidator : AbstractValidator<GetVATRemittanceCheckoutSummaryQuery>
{
    public GetVATRemittanceCheckoutSummaryQueryValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty().WithMessage("TaxFilingCaseId is required");

        RuleFor(x => x.PaymentType)
            .IsInEnum().WithMessage("Invalid payment type");

        RuleFor(x => x.SelectedMonth)
            .NotNull().WithMessage("Selected Month is required for Single plan")
            .InclusiveBetween(1, 12).WithMessage("Selected Month must be between 1 and 12")
            .When(x => x.PaymentType == VATRemittancePaymentType.Single);

        RuleFor(x => x.BundleStartMonth)
            .NotNull().WithMessage("Start Month is required for Bundle plan")
            .InclusiveBetween(1, 12).WithMessage("Start Month must be between 1 and 12")
            .When(x => x.PaymentType == VATRemittancePaymentType.Bundle);

        RuleFor(x => x.BundleEndMonth)
            .NotNull().WithMessage("EndMonth is required for Bundle plan")
            .InclusiveBetween(1, 12).WithMessage("End Month must be between 1 and 12")
            .When(x => x.PaymentType == VATRemittancePaymentType.Bundle);

        // Continuity rule: end must be strictly after start (no wrap-around like Dec→Jan or July→Feb)
        RuleFor(x => x)
            .Must(x => x.BundleEndMonth > x.BundleStartMonth)
            .WithMessage("End Month must be after Start Month")
            .When(x => x.PaymentType == VATRemittancePaymentType.Bundle && x.BundleStartMonth.HasValue && x.BundleEndMonth.HasValue);

        // Minimum 2 months (end > start already guarantees this, but be explicit for the error message)
        RuleFor(x => x)
            .Must(x => x.BundleEndMonth - x.BundleStartMonth >= 1)
            .WithMessage("Bundle plan requires a minimum of 2 months")
            .When(x => x.PaymentType == VATRemittancePaymentType.Bundle && x.BundleStartMonth.HasValue && x.BundleEndMonth.HasValue);

        RuleFor(x => x.OverdueMonths)
            .NotEmpty().WithMessage("At least one overdue month must be specified for Overdue plan")
            .When(x => x.PaymentType == VATRemittancePaymentType.Overdue);

        RuleForEach(x => x.OverdueMonths)
            .InclusiveBetween(1, 12).WithMessage("Month numbers must be between 1 and 12")
            .When(x => x.OverdueMonths != null && x.OverdueMonths.Count > 0);
    }
}

public class GetVATRemittanceCheckoutSummaryQueryHandler
    : IRequestHandler<GetVATRemittanceCheckoutSummaryQuery, VATRemittanceCheckoutSummaryResult>
{
    private readonly IVATRemittanceRepository _vatRemittanceRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IParameterRepository _parameterRepository;
    private readonly IPaymentCalculationService _paymentCalculationService;
    private readonly PaymentSettings _paymentSettings;

    public GetVATRemittanceCheckoutSummaryQueryHandler(
        IVATRemittanceRepository vatRemittanceRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICurrentUserService currentUserService,
        IParameterRepository parameterRepository,
        IPaymentCalculationService paymentCalculationService,
        IOptions<PaymentSettings> paymentSettings)
    {
        _vatRemittanceRepository = vatRemittanceRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _currentUserService = currentUserService;
        _parameterRepository = parameterRepository;
        _paymentCalculationService = paymentCalculationService;
        _paymentSettings = paymentSettings.Value;
    }

    public async Task<VATRemittanceCheckoutSummaryResult> Handle(GetVATRemittanceCheckoutSummaryQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetVATRemittanceCheckoutSummary: UserId is null",
            errorCode: ErrorCodes.UnauthorizedAccess,
            statusCode: StatusCodes.Unauthorized);

        var taxCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxCase == null)
            throw new DomainException(UserMessages.TaxFilingCaseNotFound,
                $"User {userId}: TaxFilingCase {request.TaxFilingCaseId} not found",
                ErrorCodes.ResourceNotFound, StatusCodes.NotFound);

        if (taxCase.UserId != userId)
            throw new DomainException(UserMessages.Forbidden,
                $"User {userId}: TaxFilingCase {request.TaxFilingCaseId} not owned by them",
                ErrorCodes.UnauthorizedAccess, StatusCodes.Forbidden);

        var taxYear = taxCase.TaxYear;
        var today   = DateTime.UtcNow;

        var allRemittances = (await _vatRemittanceRepository.GetByTaxFilingCaseAndYearAsync(request.TaxFilingCaseId, taxYear, cancellationToken))
            .OrderBy(r => r.VatMonth)
            .ToList();

        if (allRemittances.Count == 0)
            throw new DomainException(
                "No VAT remittance records found for the current tax year",
                $"User {userId}: no remittance rows for TaxFilingCase {request.TaxFilingCaseId} year {taxYear}",
                ErrorCodes.ResourceNotFound, StatusCodes.NotFound);

        var priceKey = request.PaymentType switch
        {
            VATRemittancePaymentType.Single  => "VATSinglePricePerMonth",
            VATRemittancePaymentType.Bundle  => "VATBundlePricePerMonth",
            VATRemittancePaymentType.Overdue => "VATOverduePricePerMonth",
            _                                => "VATSinglePricePerMonth"
        };

        var pricePerMonth = await _parameterRepository.GetDecimalAsync("TaxReturns", "VATRemittance", priceKey, cancellationToken);

        var selectedMonths = request.PaymentType switch
        {
            VATRemittancePaymentType.Single  => VATRemittanceMonthResolver.ResolveSingleMonth(allRemittances, today, request.SelectedMonth!.Value),
            VATRemittancePaymentType.Bundle  => VATRemittanceMonthResolver.ResolveBundleMonths(allRemittances, today, request.BundleStartMonth!.Value, request.BundleEndMonth!.Value),
            VATRemittancePaymentType.Overdue => VATRemittanceMonthResolver.ResolveOverdueMonths(allRemittances, today, request.OverdueMonths!),
            _                                => throw new DomainException(
                                                    "Invalid payment type",
                                                    $"Unknown VATRemittancePaymentType: {request.PaymentType}",
                                                    ErrorCodes.ValidationFailed, StatusCodes.BadRequest)
        };

        var subtotal = pricePerMonth * selectedMonths.Count;
        var isOverdue = request.PaymentType == VATRemittancePaymentType.Overdue;
        var breakdown = _paymentCalculationService.CalculatePaymentBreakdown(subtotal, 0, _paymentSettings.VATRate);

        return new VATRemittanceCheckoutSummaryResult
        {
            PlanTitle        = VATRemittanceMonthResolver.GetPlanTitle(request.PaymentType, selectedMonths),
            Months           = selectedMonths.Select(r => VATRemittanceMonthResolver.ToMonthInfo(r, isOverdue)).ToList(),
            PricePerMonth    = pricePerMonth,
            MonthCount       = selectedMonths.Count,
            SubtotalAmount   = subtotal,
            DiscountAmount   = 0,
            VATAmount        = breakdown.VATAmount,
            VATRate          = breakdown.VATRate,
            TotalAmount      = breakdown.FinalAmount,
        };
    }
}
