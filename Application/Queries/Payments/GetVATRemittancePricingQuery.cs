using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Queries.Payments;

// Enum consumed by InitializeVATRemittancePaymentCommand
public enum VATRemittancePaymentType
{
    Single = 1,
    Bundle = 2,
    Overdue = 3
}

[Authorize(AuthorizationMethod.Read, AuthorizationResource.VATRecords)]
public class GetVATRemittancePricingQuery : IRequest<VATRemittancePricingResponse>
{
    public Guid TaxFilingCaseId { get; set; }

}

public class VATRemittancePricingResponse
{
    public Guid TaxFilingCaseId { get; set; }
    public int TaxYear { get; set; }
    public VATRemittancePricingResult Single { get; set; } = new();
    public VATRemittancePricingResult Bundle { get; set; } = new();
    public VATRemittancePricingResult Overdue { get; set; } = new();
}

public class VATRemittancePricingResult
{
    /// <summary>Payment plan type label.</summary>
    public string PaymentType { get; set; } = string.Empty;

    /// <summary>Months included in this plan.</summary>
    public List<VATRemittanceMonthPricingInfo> Months { get; set; } = [];

    /// <summary>Price per single month (before VAT).</summary>
    public decimal PricePerMonth { get; set; }

    /// <summary>Whether this plan has eligible months.</summary>
    public bool IsEligible { get; set; }

    /// <summary>Reason when not eligible.</summary>
    public string? IneligibilityReason { get; set; }
}

public class VATRemittanceMonthPricingInfo
{
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public int TaxYear { get; set; }
    public VATRemittanceStatus Status { get; set; }
    public bool IsOverdue { get; set; }
}

public class GetVATRemittancePricingQueryValidator : AbstractValidator<GetVATRemittancePricingQuery>
{
    public GetVATRemittancePricingQueryValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty().WithMessage("TaxFilingCaseId is required");
    }
}

public class GetVATRemittancePricingQueryHandler : IRequestHandler<GetVATRemittancePricingQuery, VATRemittancePricingResponse>
{
    private readonly IVATRemittanceRepository _vatRemittanceRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IParameterRepository _parameterRepository;

    public GetVATRemittancePricingQueryHandler(
        IVATRemittanceRepository vatRemittanceRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICurrentUserService currentUserService,
        IParameterRepository parameterRepository)
    {
        _vatRemittanceRepository = vatRemittanceRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _currentUserService = currentUserService;
        _parameterRepository = parameterRepository;
    }

    public async Task<VATRemittancePricingResponse> Handle(GetVATRemittancePricingQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetVATRemittancePricing: UserId is null",
            errorCode: ErrorCodes.UnauthorizedAccess,
            statusCode: StatusCodes.Unauthorized);

        var taxCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxCase == null)
            throw new DomainException(UserMessages.TaxFilingCaseNotFound, 
                $"User {userId}: TaxFilingCase {request.TaxFilingCaseId} not found", ErrorCodes.ResourceNotFound, StatusCodes.NotFound);

        if (taxCase.UserId != userId)
            throw new DomainException(UserMessages.Forbidden,
                $"User {userId}: TaxFilingCase {request.TaxFilingCaseId} not owned by them", ErrorCodes.UnauthorizedAccess, StatusCodes.Forbidden);

        var taxYear = taxCase.TaxYear;
        var allRemittances = (await _vatRemittanceRepository.GetByTaxFilingCaseAndYearAsync(request.TaxFilingCaseId, taxYear, cancellationToken))
            .OrderBy(r => r.VatMonth)
            .ToList();

        // Sequential awaits — EF Core DbContext is not thread-safe and cannot handle concurrent operations on the same instance (one per request).
        var singlePrice  = await _parameterRepository.GetDecimalAsync("TaxReturns", "VATRemittance", "VATSinglePricePerMonth",  cancellationToken);
        var bundlePrice  = await _parameterRepository.GetDecimalAsync("TaxReturns", "VATRemittance", "VATBundlePricePerMonth",  cancellationToken);
        var overduePrice = await _parameterRepository.GetDecimalAsync("TaxReturns", "VATRemittance", "VATOverduePricePerMonth", cancellationToken);

        var today = DateTime.UtcNow;

        var overdueMonths = allRemittances
            .Where(r => r.VATRemittanceStatus == VATRemittanceStatus.NotStarted && today > r.FMTProcessingCutOff)
            .ToList();

        return new VATRemittancePricingResponse
        {
            TaxFilingCaseId = request.TaxFilingCaseId,
            TaxYear         = taxYear,
            Single          = allRemittances.Count == 0
                                ? Ineligible(VATRemittancePaymentType.Single,  "No VAT remittance records found for the current tax year")
                                : BuildSinglePricing(allRemittances, singlePrice, today),
            Bundle          = allRemittances.Count == 0
                                ? Ineligible(VATRemittancePaymentType.Bundle,  "No VAT remittance records found for the current tax year")
                                : BuildBundlePricing(allRemittances, bundlePrice, today),
            Overdue         = allRemittances.Count == 0
                                ? Ineligible(VATRemittancePaymentType.Overdue, "No VAT remittance records found for the current tax year")
                                : BuildOverduePricing(overdueMonths, overduePrice),
        };
    }

    private VATRemittancePricingResult BuildSinglePricing(List<VATRemittance> allRemittances, decimal pricePerMonth, DateTime today)
    {
        // Rule: if today is on or before the 14th, the previous month's VAT is still
        // actionable (deadline hasn't passed). After the 14th the current month opens.
        int targetMonth = today.Day <= 14 ? today.Month - 1 : today.Month;

        // January edge case: day <= 14 resolves to month 0 (December of the prior year)
        // which has no record in the current tax year — fall back to January.
        if (targetMonth == 0) targetMonth = 1;

        var target = allRemittances.FirstOrDefault(r => r.VatMonth == targetMonth && r.VATRemittanceStatus == VATRemittanceStatus.NotStarted);

        if (target == null)
        {
            var monthName = System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(targetMonth);
            return Ineligible(VATRemittancePaymentType.Single,
                $"{monthName} has already been filed or is not available for single month remittance");
        }

        return BuildResult(VATRemittancePaymentType.Single,
            [ToMonthInfo(target, isOverdue: false)],
            pricePerMonth);
    }

    private VATRemittancePricingResult BuildBundlePricing(List<VATRemittance> allRemittances, decimal pricePerMonth, DateTime today)
    {
        // Same start-month rule as Single: day <= 14 means previous month's deadline
        // hasn't passed yet, so it's still actionable. After the 14th, current month opens.
        int startMonth = today.Day <= 14 ? today.Month - 1 : today.Month;

        // January edge case: day <= 14 resolves to month 0 (December of the prior year)
        // which has no record in the current tax year — fall back to January.
        if (startMonth == 0) startMonth = 1;

        // Bundle spans from startMonth through December, NotStarted months only.
        var bundleMonths = allRemittances
            .Where(r => r.VatMonth >= startMonth && r.VATRemittanceStatus == VATRemittanceStatus.NotStarted)
            .OrderBy(r => r.VatMonth)
            .ToList();

        // December edge case (day > 14): startMonth = 12, only December remains — not enough for a bundle.
        if (bundleMonths.Count < 2)
            return Ineligible(VATRemittancePaymentType.Bundle,
                bundleMonths.Count == 0
                    ? "No eligible months available for bundle remittance"
                    : "Only one month remaining in the tax year - use the Single month option instead");

        return BuildResult(VATRemittancePaymentType.Bundle,
            bundleMonths.Select(r => ToMonthInfo(r, isOverdue: false)).ToList(),
            pricePerMonth);
    }

    private VATRemittancePricingResult BuildOverduePricing(List<VATRemittance> overdueMonths, decimal pricePerMonth)
    {
        if (overdueMonths.Count == 0)
            return Ineligible(VATRemittancePaymentType.Overdue, "No overdue months found");

        var months = overdueMonths.Select(r => ToMonthInfo(r, isOverdue: true)).ToList();
        return BuildResult(VATRemittancePaymentType.Overdue, months, pricePerMonth);
    }

    private VATRemittancePricingResult BuildResult(VATRemittancePaymentType paymentType, List<VATRemittanceMonthPricingInfo> months, decimal pricePerMonth) =>
        new()
        {
            PaymentType   = paymentType.ToString(),
            Months        = months,
            PricePerMonth = pricePerMonth,
            IsEligible    = true
        };

    private static VATRemittancePricingResult Ineligible(VATRemittancePaymentType paymentType, string reason) =>
        new()
        {
            PaymentType         = paymentType.ToString(),
            IsEligible          = false,
            IneligibilityReason = reason,
            Months              = []
        };

    private static VATRemittanceMonthPricingInfo ToMonthInfo(VATRemittance r, bool isOverdue) =>
        new()
        {
            Month     = r.VatMonth,
            MonthName = System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(r.VatMonth),
            TaxYear   = r.TaxYear,
            Status    = r.VATRemittanceStatus,
            IsOverdue = isOverdue
        };
}
