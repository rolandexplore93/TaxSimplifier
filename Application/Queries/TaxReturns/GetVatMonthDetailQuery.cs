using Application.Common.Pagination;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Queries.TaxReturns;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.VATRecords)]
public class GetVatMonthDetailQuery : IRequest<GetVatMonthDetailResult>, IPaginatedRequest
{
    [Required]
    public Guid TaxFilingCaseId { get; set; }

    [Required]
    public int TaxYear { get; set; }

    [Required]
    [Range(1, 12)]
    public int Month { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 50;
}

public class GetVatMonthDetailResult
{
    public int TaxYear { get; set; }
    public int Month { get; set; }
    public PagedResult<VatRowRecord> Rows { get; set; } = new();
}

public class VatRowRecord
{
    public string BookkeepingType { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal VATAmount { get; set; }
    public DateTime TransactionDate { get; set; }
}

public class GetVatMonthDetailQueryValidator : AbstractValidator<GetVatMonthDetailQuery>
{
    public GetVatMonthDetailQueryValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty().WithMessage("Tax filing case ID is required");

        RuleFor(x => x.TaxYear)
            .InclusiveBetween(2000, 2100).WithMessage("Tax year must be a valid 4-digit year");

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12).WithMessage("Month must be between 1 and 12");

        RuleFor(x => x.Page)
            .GreaterThan(0).WithMessage("Page must be greater than 0");

        RuleFor(x => x.PageSize)
            .GreaterThan(0).WithMessage("Page size must be greater than 0")
            .LessThanOrEqualTo(100).WithMessage("Page size cannot exceed 100");
    }
}

public class GetVatMonthDetailQueryHandler : IRequestHandler<GetVatMonthDetailQuery, GetVatMonthDetailResult>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetVatMonthDetailQueryHandler(
        IBookkeepingRepository bookkeepingRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICurrentUserService currentUserService)
    {
        _bookkeepingRepository = bookkeepingRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _currentUserService = currentUserService;
    }

    public async Task<GetVatMonthDetailResult> Handle(GetVatMonthDetailQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetVatMonthDetail: User ID is null",
            errorCode: ErrorCodes.UnauthorizedAccess,
            statusCode: StatusCodes.Unauthorized);

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: UserMessages.TaxFilingCaseNotFound,
                logMessage: $"User {userId} - GetVatMonthDetail: TaxFilingCase {request.TaxFilingCaseId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        var hasElevatedAccess = DomainUtil.HasAnyRole(userContext.Roles, DomainUtil.GetSet4Roles());
        if (!hasElevatedAccess && taxFilingCase.UserId != userId)
        {
            throw new DomainException(
                userMessage: UserMessages.Forbidden,
                logMessage: $"User {userId} - GetVatMonthDetail: Attempted to access TaxFilingCase {request.TaxFilingCaseId} owned by another user",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }

        var (pagedItems, totalCount) = await _bookkeepingRepository.GetVatRecordsAsync(
            request.TaxFilingCaseId,
            request.Month,
            request.Page,
            request.PageSize,
            cancellationToken);

        var rows = PagedResult<VatRowRecord>.Create(
            pagedItems.Select(x => new VatRowRecord
            {
                BookkeepingType = x.BookkeepingType.ToString(),
                Description = x.Description,
                VATAmount = x.VATAmountNaira ?? x.VATAmount,
                TransactionDate = x.TransactionDate
            }),
            totalCount,
            request.Page,
            request.PageSize);

        return new GetVatMonthDetailResult
        {
            TaxYear = request.TaxYear,
            Month = request.Month,
            Rows = rows
        };
    }
}
