using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Queries.Bookkeeping;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TaxReturns)]
public class GetBookkeepingByTaxFilingCaseQuery : IRequest<GetBookkeepingByTaxFilingCaseResult>
{
    public Guid TaxFilingCaseId { get; set; }
    public BookkeepingType? FilterByType { get; set; }
}

public class GetBookkeepingByTaxFilingCaseResult
{
    public List<BookkeepingDto> Records { get; set; } = new();
    public int TotalCount { get; set; }
    public BookkeepingSummary Summary { get; set; }
}

public class BookkeepingDto
{
    public Guid Id { get; set; }
    public BookkeepingType BookkeepingType { get; set; }
    public string Category { get; set; }
    public string? Description { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal VATAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; }
    public DateTime TransactionDate { get; set; }
    public bool IsFileUploaded { get; set; }
    public string? SourceOfIncome { get; set; }
    public string? CountryOfIncomeSource { get; set; }
    public decimal? ConversionRate { get; set; }
    public bool? IsDeductible { get; set; }
    public bool? IsReconciled { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}

public class BookkeepingSummary
{
    public int TotalInflowCount { get; set; }
    public int TotalExpenseCount { get; set; }
    public decimal TotalInflowAmount { get; set; }
    public decimal TotalExpenseAmount { get; set; }
    public decimal NetAmount { get; set; }
}

public class GetBookkeepingByTaxFilingCaseQueryValidator : AbstractValidator<GetBookkeepingByTaxFilingCaseQuery>
{
    public GetBookkeepingByTaxFilingCaseQueryValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
      .NotEmpty().WithMessage("Tax filing case ID is required");
    }
}

public class GetBookkeepingByTaxFilingCaseQueryHandler : IRequestHandler<GetBookkeepingByTaxFilingCaseQuery, GetBookkeepingByTaxFilingCaseResult>
{
    private readonly IBookkeepingRepository _repository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetBookkeepingByTaxFilingCaseQueryHandler(
        IBookkeepingRepository repository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _currentUserService = currentUserService;
    }

    public async Task<GetBookkeepingByTaxFilingCaseResult> Handle(GetBookkeepingByTaxFilingCaseQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "GetBookkeeping: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: "Tax filing case not found",
                logMessage: $"TaxFilingCase {request.TaxFilingCaseId} not found",
                errorCode: "TAX_FILING_CASE_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (taxFilingCase.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to tax filing case",
                logMessage: $"User {userId} attempted to access TaxFilingCase {request.TaxFilingCaseId}",
                errorCode: "UNAUTHORIZED_ACCESS",
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        var records = request.FilterByType.HasValue
        ? await _repository.GetByTypeAsync(request.TaxFilingCaseId, request.FilterByType.Value)
              : await _repository.GetByTaxFilingCaseIdAsync(request.TaxFilingCaseId);

        var bookkeepingDtos = records.Select(r => new BookkeepingDto
        {
            Id = r.Id,
            BookkeepingType = r.BookkeepingType,
            Category = r.Category,
            Description = r.Description,
            SubtotalAmount = r.SubtotalAmount,
            VATAmount = r.VATAmount,
            TotalAmount = r.TotalAmount,
            Currency = r.Currency,
            TransactionDate = r.TransactionDate,
            IsFileUploaded = r.IsFileUploaded,
            SourceOfIncome = r.SourceOfIncome,
            CountryOfIncomeSource = r.CountryOfIncomeSource,
            ConversionRate = r.ConversionRate,
            IsDeductible = r.IsDeductible,
            IsReconciled = r.IsReconciled,
            CreatedAt = r.CreatedAt,
            ModifiedAt = r.ModifiedAt
        }).ToList();

        var inflowRecords = bookkeepingDtos.Where(x => x.BookkeepingType == BookkeepingType.Inflow).ToList();
        var expenseRecords = bookkeepingDtos.Where(x => x.BookkeepingType == BookkeepingType.Expense).ToList();

        var summary = new BookkeepingSummary
        {
            TotalInflowCount = inflowRecords.Count,
            TotalExpenseCount = expenseRecords.Count,
            TotalInflowAmount = inflowRecords.Sum(x => x.TotalAmount),
            TotalExpenseAmount = expenseRecords.Sum(x => x.TotalAmount),
            NetAmount = inflowRecords.Sum(x => x.TotalAmount) - expenseRecords.Sum(x => x.TotalAmount)
        };

        return new GetBookkeepingByTaxFilingCaseResult
        {
            Records = bookkeepingDtos,
            TotalCount = bookkeepingDtos.Count,
            Summary = summary
        };
    }
}
