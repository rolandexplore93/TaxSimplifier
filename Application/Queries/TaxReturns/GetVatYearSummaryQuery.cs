using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Queries.TaxReturns;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.VATRecords)]
public class GetVatYearSummaryQuery : IRequest<GetVatYearSummaryResult>
{
    [Required]
    public Guid TaxFilingCaseId { get; set; }

    [Required]
    public int TaxYear { get; set; }
}

public class GetVatYearSummaryResult
{
    public int TaxYear { get; set; }
    public string VATRegistrationStatus { get; set; }

    /// <summary>True if the tax profile has at least one income or expense record 
    /// with a non-zero VATAmountNaira for this tax year.</summary>
    public bool HasVATRecord { get; set; }
    public List<VatMonthOverview> YearSummaries { get; set; } = new();
}


public class VatMonthOverview
{
    public int Month { get; set; }
    public string MonthLabel { get; set; } = string.Empty;
    public decimal OutputVAT { get; set; }
    public decimal InputVAT { get; set; }
    public decimal NetVAT { get; set; }
    public string OutputVATDescription { get; set; } = "This is the VAT you charged your customers on your sales.";
    public string InputVATDescription { get; set; } = "This is the VAT you paid on your business expenses.";
    public string NetVATPositiveLabel { get; set; } = "Payable";
    public string NetVATNegativeLabel { get; set; } = "Recoverable";
    public string NetVATDescription { get; set; } = string.Empty;
    public VATRemittanceInfo? VATRemittance { get; set; }
}

public class VATRemittanceInfo
{
    public VATRemittanceStatus Status { get; set; }
    public string DisplayStatus { get; set; } = string.Empty;
    public DateTime RemittanceDeadline { get; set; }
    public DateTime FMTProcessingCutOff { get; set; }
    public DateTime WarningThresholdDate { get; set; }
}

public class GetVatYearSummaryQueryValidator : AbstractValidator<GetVatYearSummaryQuery>
{
    public GetVatYearSummaryQueryValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty().WithMessage("Tax filing case ID is required");

        RuleFor(x => x.TaxYear)
            .InclusiveBetween(2000, 2100).WithMessage("Tax year must be a valid 4-digit year");
    }
}

public class GetVatYearSummaryQueryHandler : IRequestHandler<GetVatYearSummaryQuery, GetVatYearSummaryResult>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IVATRemittanceRepository _vatRemittanceRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetVatYearSummaryQueryHandler(
        IBookkeepingRepository bookkeepingRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IVATRemittanceRepository vatRemittanceRepository,
        ICurrentUserService currentUserService)
    {
        _bookkeepingRepository = bookkeepingRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _vatRemittanceRepository = vatRemittanceRepository;
        _currentUserService = currentUserService;
    }

    public async Task<GetVatYearSummaryResult> Handle(GetVatYearSummaryQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetVatYearSummary: User ID is null",
            errorCode: ErrorCodes.UnauthorizedAccess,
            statusCode: StatusCodes.Unauthorized);

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: UserMessages.TaxFilingCaseNotFound,
                logMessage: $"User {userId} - GetVatYearSummary: TaxFilingCase {request.TaxFilingCaseId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        var hasElevatedAccess = DomainUtil.HasAnyRole(userContext.Roles, DomainUtil.GetSet4Roles());
        if (!hasElevatedAccess && taxFilingCase.UserId != userId)
        {
            throw new DomainException(
                userMessage: UserMessages.Forbidden,
                logMessage: $"User {userId} - GetVatYearSummary: Attempted to access TaxFilingCase {request.TaxFilingCaseId} owned by another user",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }

        var monthTotals = await _bookkeepingRepository.GetVatYearTotalsAsync(request.TaxFilingCaseId, request.TaxYear, cancellationToken);
        var remittanceRows = await _vatRemittanceRepository.GetByTaxFilingCaseAndYearAsync(request.TaxFilingCaseId, request.TaxYear, cancellationToken);
        var remittanceByMonth = remittanceRows.ToDictionary(r => r.VatMonth);
        var today = DateTime.UtcNow.Date;

        // Build a full 12-month grid, filling months with no records as zero.
        var calendar = System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat;
        var yearSummaries = Enumerable.Range(1, 12).Select(month =>
        {
            var entry = monthTotals.FirstOrDefault(x => x.Month == month);
            var outputVat = entry?.OutputVAT ?? 0m;
            var inputVat  = entry?.InputVAT  ?? 0m;
            var netVat    = entry?.NetVAT    ?? 0m;

            var netVatDescription = netVat == 0
                ? "You do not owe or have any VAT credit for this period."
                : netVat > 0
                    ? "This is the VAT you need to remit to the government for this period."
                    : "This is excess VAT from your expenses that can be applied to reduce future VAT payments.";

            VATRemittanceInfo? remittanceInfo = null;
            if (remittanceByMonth.TryGetValue(month, out var remittance))
            {
                remittanceInfo = new VATRemittanceInfo
                {
                    Status = remittance.VATRemittanceStatus,
                    DisplayStatus = DisplayNameHelper.GetVATRemittanceStatusDisplayName(remittance.VATRemittanceStatus, today, remittance.FMTProcessingCutOff, remittance.WarningThresholdDate),
                    RemittanceDeadline = remittance.RemittanceDeadline,
                    FMTProcessingCutOff = remittance.FMTProcessingCutOff,
                    WarningThresholdDate = remittance.WarningThresholdDate
                };
            }

            return new VatMonthOverview
            {
                Month = month,
                MonthLabel = $"{calendar.GetMonthName(month)} {request.TaxYear}",
                OutputVAT = outputVat,
                InputVAT = inputVat,
                NetVAT = netVat,
                NetVATDescription = netVatDescription,
                VATRemittance = remittanceInfo
            };
        }).ToList();

        return new GetVatYearSummaryResult
        {
            TaxYear               = request.TaxYear,
            VATRegistrationStatus = DisplayNameHelper.GetVATRegistrationStatusDisplayName(taxFilingCase.VATRegistrationStatus),
            HasVATRecord          = monthTotals.Any(),
            YearSummaries         = yearSummaries
        };
    }
}
