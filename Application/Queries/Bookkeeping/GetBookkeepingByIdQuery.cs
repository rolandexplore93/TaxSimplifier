using Application.Common.Logging;
using Application.DTOs.TaxReturn;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using System.Globalization;
using System.Text.Json.Serialization;

namespace Application.Queries.Bookkeeping;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TaxReturns)]
public class GetBookkeepingByIdQuery : IRequest<GetBookkeepingByIdResult>
{
    [JsonIgnore]
    public Guid Id { get; set; }
}

public class GetBookkeepingByIdResult
{
    public BookkeepingResult Bookkeeping { get; set; }
    public List<MediaFileResult> Receipts { get; set; } = new();
    public List<BankStatementResult> BankStatements { get; set; } = new();
}

public class MediaFileResult
{
    public Guid Id { get; set; }
    public string? OriginalFileName { get; set; }
}

public class GetBookkeepingByIdQueryValidator : AbstractValidator<GetBookkeepingByIdQuery>
{
    public GetBookkeepingByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Bookkeeping ID is required");
    }
}

public class GetBookkeepingByIdQueryHandler : IRequestHandler<GetBookkeepingByIdQuery, GetBookkeepingByIdResult>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly IBookkeepingItemRepository _bookkeepingItemRepository;
    private readonly IMediaRepository _mediaRepository;
    private readonly IBankStatementRepository _bankStatementRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;

    public GetBookkeepingByIdQueryHandler(
        IBookkeepingRepository bookkeepingRepository,
        IBookkeepingItemRepository bookkeepingItemRepository,
        IMediaRepository mediaRepository,
        IBankStatementRepository bankStatementRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICurrentUserService currentUserService,
        ILoggerManager logger)
    {
        _bookkeepingRepository = bookkeepingRepository;
        _bookkeepingItemRepository = bookkeepingItemRepository;
        _mediaRepository = mediaRepository;
        _bankStatementRepository = bankStatementRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<GetBookkeepingByIdResult> Handle(GetBookkeepingByIdQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetBookkeepingById: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var bookkeeping = await _bookkeepingRepository.GetByIdAsync(request.Id);
        if (bookkeeping == null)
        {
            throw new DomainException(
                userMessage: UserMessages.BookkeepingRecordNotFound,
                logMessage: $"Bookkeeping {request.Id} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(bookkeeping.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: UserMessages.TaxFilingCaseNotFound,
                logMessage: $"TaxFilingCase {bookkeeping.TaxFilingCaseId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        if (taxFilingCase.UserId != userId)
        {
            throw new DomainException(
                userMessage: UserMessages.Forbidden,
                logMessage: $"User {userId} attempted to access Bookkeeping {request.Id}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }

        // (a) Build bookkeeping result with items
        var bookkeepingResult = await MapToBookkeepingResultAsync(bookkeeping, cancellationToken);

        // (b) Get receipt metadata (actual file content served via FileDownloadController)
        var receipts = await GetReceiptsAsync(bookkeeping.Id);

        // (c) Get bank statement metadata for the bookkeeping's month/year
        var monthName = CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(bookkeeping.TransactionDate.Month);
        var year = bookkeeping.TransactionDate.Year;
        var bankStatements = await GetBankStatementsAsync(bookkeeping.TaxFilingCaseId, monthName, year);

        _logger.LogInfo("Retrieved bookkeeping detail {BookkeepingId} with {ReceiptCount} receipts and {BankStatementCount} bank statements",
            request.Id, receipts.Count, bankStatements.Count);

        return new GetBookkeepingByIdResult
        {
            Bookkeeping = bookkeepingResult,
            Receipts = receipts,
            BankStatements = bankStatements
        };
    }

    private async Task<BookkeepingResult> MapToBookkeepingResultAsync(
        Domain.Entities.Bookkeeping entry, CancellationToken cancellationToken)
    {
        List<BookkeepingItemResult>? items = null;
        if (entry.BookkeepingType == BookkeepingType.Expense)
        {
            var bookkeepingItems = await _bookkeepingItemRepository.GetByBookkeepingIdAsync(entry.Id, cancellationToken);
            if (bookkeepingItems.Any())
            {
                var rate = entry.ConversionRate ?? 1m;
                items = bookkeepingItems.Select((i, index) => new BookkeepingItemResult
                {
                    //SN = index + 1,
                    Id = i.Id,
                    ItemName = i.ItemName,
                    Amount = i.Amount,
                    AmountInNaira = i.Amount * rate,
                    IsDeductible = i.IsDeductible
                }).ToList();
            }
        }

        return new BookkeepingResult
        {
            Id = entry.Id,
            BookkeepingType = entry.BookkeepingType,
            Category = entry.Category,
            Description = entry.Description,
            Currency = entry.Currency,
            SubtotalAmount = entry.SubtotalAmount,
            VATAmount = entry.VATAmount,
            TotalAmount = entry.TotalAmount,
            ConversionRate = entry.ConversionRate,
            SubtotalAmountNaira = entry.SubtotalAmountNaira,
            VATAmountNaira = entry.VATAmountNaira,
            TotalAmountNaira = entry.TotalAmountNaira,
            TransactionDate = entry.TransactionDate,
            SourceOfIncome = entry.SourceOfIncome,
            CountryOfIncomeSource = entry.CountryOfIncomeSource,
            HasDeductibleItems = entry.HasDeductibleItems,
            IsReconciled = entry.IsReconciled,
            PaymentMethod = entry.PaymentMethod?.ToString(),
            Vendor = entry.Vendor,
            BookkeepingEntryStatus = entry.BookkeepingEntryStatus.ToString(),
            IsFileUploaded = entry.IsFileUploaded,
            FileUrl = null, // Signed URLs are in the Receipts array instead
            NumberOfItems = entry.NumberOfItems,
            Items = items,
            CreatedAt = entry.CreatedAt,
            ModifiedAt = entry.ModifiedAt
        };
    }

    private async Task<List<MediaFileResult>> GetReceiptsAsync(Guid bookkeepingId)
    {
        var mediaFiles = await _mediaRepository.GetByBookkeepingIdAsync(bookkeepingId);

        return mediaFiles.Select(media => new MediaFileResult
        {
            Id = media.Id,
            OriginalFileName = media.OriginalFileName
        }).ToList();
    }

    private async Task<List<BankStatementResult>> GetBankStatementsAsync(Guid taxFilingCaseId, string month, int year)
    {
        var statements = await _bankStatementRepository.GetAllByTaxFilingCaseAndMonthYearAsync(taxFilingCaseId, month, year);

        return statements.Select(statement => new BankStatementResult
        {
            Id = statement.Id,
            FileName = statement.FileName,
            BankName = statement.BankName,
            AccountNumber = statement.AccountNumber,
            Month = statement.Month,
            Year = statement.Year,
            IsReconciled = statement.IsReconciled,
            DateUploaded = statement.CreatedAt
        }).ToList();
    }
}
