using Application.DTOs.TaxReturn;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using Domain.Helpers;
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
    public List<BookkeepingResult> Records { get; set; } = new();
    public int TotalCount { get; set; }
    public BookkeepingSummary Summary { get; set; }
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
    private readonly IBookkeepingItemRepository _bookkeepingItemRepository;
    private readonly IMediaRepository _mediaRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetBookkeepingByTaxFilingCaseQueryHandler(
        IBookkeepingRepository repository,
        IBookkeepingItemRepository bookkeepingItemRepository,
        IMediaRepository mediaRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _bookkeepingItemRepository = bookkeepingItemRepository;
        _mediaRepository = mediaRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _currentUserService = currentUserService;
    }

    public async Task<GetBookkeepingByTaxFilingCaseResult> Handle(GetBookkeepingByTaxFilingCaseQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetBookkeeping: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: UserMessages.TaxFilingCaseNotFound,
                logMessage: $"TaxFilingCase {request.TaxFilingCaseId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        if (taxFilingCase.UserId != userId)
        {
            throw new DomainException(
                userMessage: UserMessages.Forbidden,
                logMessage: $"User {userId} attempted to access TaxFilingCase {request.TaxFilingCaseId}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }

        var records = request.FilterByType.HasValue
            ? await _repository.GetByTypeAsync(request.TaxFilingCaseId, request.FilterByType.Value)
            : await _repository.GetByTaxFilingCaseIdAsync(request.TaxFilingCaseId);

        var bookkeepingResults = new List<BookkeepingResult>();
        decimal totalDeductibleAmount = 0;

        foreach (var r in records)
        {
            // Get items for expense type
            List<BookkeepingItemResult>? items = null;
            if (r.BookkeepingType == BookkeepingType.Expense)
            {
                var bookkeepingItems = await _bookkeepingItemRepository.GetByBookkeepingIdAsync(r.Id, cancellationToken);
                if (bookkeepingItems.Any())
                {
                    var rate = r.ConversionRate ?? 1m;
                    items = bookkeepingItems.Select((i, index) => new BookkeepingItemResult
                    {
                        //SN = index + 1,
                        Id = i.Id,
                        ItemName = i.ItemName,
                        Amount = i.Amount,
                        AmountInNaira = i.Amount * rate,
                        IsDeductible = i.IsDeductible
                    }).ToList();

                    totalDeductibleAmount += items
                        .Where(i => i.IsDeductible == true)
                        .Sum(i => i.AmountInNaira);
                }
            }

            string? fileUrl = null;
            if (r.IsFileUploaded)
            {
                var media = await _mediaRepository.FirstOrDefaultAsync(m => m.BookkeepingId == r.Id, cancellationToken);
                if (media != null)
                {
                    fileUrl = $"/api/files/media/{media.Id}";
                }
            }

            bookkeepingResults.Add(new BookkeepingResult
            {
                Id = r.Id,
                BookkeepingType = r.BookkeepingType,
                Category = r.Category,
                Description = r.Description,
                Currency = r.Currency,
                SubtotalAmount = r.SubtotalAmount,
                VATAmount = r.VATAmount,
                TotalAmount = r.TotalAmount,
                ConversionRate = r.ConversionRate,
                SubtotalAmountNaira = r.SubtotalAmountNaira,
                VATAmountNaira = r.VATAmountNaira,
                TotalAmountNaira = r.TotalAmountNaira,
                TransactionDate = r.TransactionDate,
                SourceOfIncome = r.SourceOfIncome,
                CountryOfIncomeSource = r.CountryOfIncomeSource,
                HasDeductibleItems = r.HasDeductibleItems,
                IsReconciled = r.IsReconciled,
                IsFileUploaded = r.IsFileUploaded,
                FileUrl = fileUrl,
                NumberOfItems = r.NumberOfItems,
                Items = items,
                CreatedAt = r.CreatedAt,
                ModifiedAt = r.ModifiedAt
            });
        }

        var inflowRecords = bookkeepingResults.Where(x => x.BookkeepingType == BookkeepingType.Inflow).ToList();
        var expenseRecords = bookkeepingResults.Where(x => x.BookkeepingType == BookkeepingType.Expense).ToList();

        var summary = new BookkeepingSummary
        {
            TotalInflowCount = inflowRecords.Count,
            TotalExpenseCount = expenseRecords.Count,
            TotalInflowAmount = inflowRecords.Sum(x => DomainUtil.ResolveAmountInNaira(x.TotalAmountNaira, x.TotalAmount, x.ConversionRate)),
            TotalExpenseAmount = expenseRecords.Sum(x => DomainUtil.ResolveAmountInNaira(x.TotalAmountNaira, x.TotalAmount, x.ConversionRate)),
            TotalDeductibleAmount = totalDeductibleAmount,
            NetAmount = inflowRecords.Sum(x => DomainUtil.ResolveAmountInNaira(x.TotalAmountNaira, x.TotalAmount, x.ConversionRate))
                - expenseRecords.Sum(x => DomainUtil.ResolveAmountInNaira(x.TotalAmountNaira, x.TotalAmount, x.ConversionRate))
        };

        return new GetBookkeepingByTaxFilingCaseResult
        {
            Records = bookkeepingResults,
            TotalCount = bookkeepingResults.Count,
            Summary = summary
        };
    }
}
