using Application.Common.Logging;
using Application.DTOs.TaxReturn;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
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
    public string? FileContentBase64 { get; set; }
    public string? ContentType { get; set; }
    public string? DataUrl { get; set; }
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
    private readonly ICloudStorageService _cloudStorageService;
    private readonly IFileEncryptionService _fileEncryptionService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;

    public GetBookkeepingByIdQueryHandler(
        IBookkeepingRepository bookkeepingRepository,
        IBookkeepingItemRepository bookkeepingItemRepository,
        IMediaRepository mediaRepository,
        IBankStatementRepository bankStatementRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICloudStorageService cloudStorageService,
        IFileEncryptionService fileEncryptionService,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILoggerManager logger)
    {
        _bookkeepingRepository = bookkeepingRepository;
        _bookkeepingItemRepository = bookkeepingItemRepository;
        _mediaRepository = mediaRepository;
        _bankStatementRepository = bankStatementRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _cloudStorageService = cloudStorageService;
        _fileEncryptionService = fileEncryptionService;
        _currentUserService = currentUserService;
        _auditService = auditService;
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

        // (b) Get receipts/proof files with decrypted Base64 content
        var receipts = await GetReceiptsAsync(bookkeeping.Id);

        // (c) Get bank statements for the bookkeeping's month/year with decrypted Base64 content
        var monthName = CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(bookkeeping.TransactionDate.Month);
        var year = bookkeeping.TransactionDate.Year;
        var bankStatements = await GetBankStatementsAsync(bookkeeping.TaxFilingCaseId, monthName, year);

        // (d) Audit log file access with IP and user context
        if (receipts.Count > 0 || bankStatements.Count > 0)
        {
            await _auditService.LogWithPayloadAsync(
                AuditActionTags.FILE_DOWNLOADED,
                userId,
                userContext.Email,
                userContext.Roles,
                userContext.IpAddress,
                userContext.UserAgent,
                null,
                new
                {
                    BookkeepingId = bookkeeping.Id,
                    ReceiptCount = receipts.Count,
                    BankStatementCount = bankStatements.Count,
                    ReceiptIds = receipts.Select(r => r.Id).ToList(),
                    BankStatementIds = bankStatements.Select(b => b.Id).ToList()
                },
                AuditSeverity.Information);
        }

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
                items = bookkeepingItems.Select(i => new BookkeepingItemResult
                {
                    Id = i.Id,
                    ItemName = i.ItemName,
                    Amount = i.Amount,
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
        var results = new List<MediaFileResult>();

        foreach (var media in mediaFiles)
        {
            var (fileContentBase64, contentType) = await DownloadAndDecryptFileAsync(media.CloudPublicId);

            results.Add(new MediaFileResult
            {
                Id = media.Id,
                OriginalFileName = media.OriginalFileName,
                FileContentBase64 = fileContentBase64,
                ContentType = contentType,
                DataUrl = $"data:{contentType};base64,{fileContentBase64}"
            });
        }

        return results;
    }

    private async Task<List<BankStatementResult>> GetBankStatementsAsync(Guid taxFilingCaseId, string month, int year)
    {
        var statements = await _bankStatementRepository.GetAllByTaxFilingCaseAndMonthYearAsync(taxFilingCaseId, month, year);

        var results = new List<BankStatementResult>();

        foreach (var statement in statements)
        {
            var (fileContentBase64, contentType) = await DownloadAndDecryptFileAsync(statement.CloudPublicId);

            results.Add(new BankStatementResult
            {
                Id = statement.Id,
                FileName = statement.FileName,
                FileContentBase64 = fileContentBase64,
                ContentType = contentType,
                DataUrl = $"data:{contentType};base64,{fileContentBase64}",
                BankName = statement.BankName,
                AccountNumber = statement.AccountNumber,
                Month = statement.Month,
                Year = statement.Year,
                IsReconciled = statement.IsReconciled,
                DateUploaded = statement.CreatedAt
            });
        }

        return results;
    }

    private async Task<(string fileContentBase64, string contentType)> DownloadAndDecryptFileAsync(string cloudPublicId)
    {
        var downloadResult = await _cloudStorageService.DownloadFileAsync(cloudPublicId);
        var decryptedStream = await _fileEncryptionService.DecryptAsync(downloadResult.Content);

        using var buffer = new MemoryStream();
        await decryptedStream.CopyToAsync(buffer);

        return (Convert.ToBase64String(buffer.ToArray()), downloadResult.ContentType);
    }
}
