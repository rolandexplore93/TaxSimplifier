using Application.Common.Logging;
using Application.Common.Models;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Bookkeeping;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.TaxReturns)]
public class UpdateBookkeepingCommand : IRequest<BookkeepingResult>
{
    [JsonIgnore]
    public Guid Id { get; set; }

    [JsonIgnore]
    public BookkeepingType BookkeepingType { get; set; }

    [Required]
    [MaxLength(50)]
    public string Category { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required]
    [Range(0, double.MaxValue)]
    public decimal SubtotalAmount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal VATAmount { get; set; }

    [Required]
    [Range(0, double.MaxValue)]
    public decimal TotalAmount { get; set; }

    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "NGN";

    [Required]
    public DateTime TransactionDate { get; set; }

    [MaxLength(100)]
    public string? SourceOfIncome { get; set; }

    [MaxLength(50)]
    public string? CountryOfIncomeSource { get; set; }

    /// <summary>
    /// Number of items on the receipt. Required for Expense type.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int? NumberOfItems { get; set; }

    public List<BookkeepingItemInput>? Items { get; set; }

    public Stream? FileStream { get; set; }
    public string? FileName { get; set; }
    public long? FileSizeInBytes { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class UpdateBookkeepingCommandValidator : AbstractValidator<UpdateBookkeepingCommand>
{
    public UpdateBookkeepingCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Bookkeeping ID is required");

        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Category is required")
            .MaximumLength(50);

        RuleFor(x => x.Description)
            .MaximumLength(500);

        RuleFor(x => x.SubtotalAmount)
            .GreaterThanOrEqualTo(0).WithMessage("Subtotal amount must be greater than or equal to 0");

        RuleFor(x => x.VATAmount)
            .GreaterThanOrEqualTo(0).WithMessage("VAT amount must be greater than or equal to 0");

        RuleFor(x => x.TotalAmount)
            .GreaterThanOrEqualTo(0).WithMessage("Total amount must be greater than or equal to 0");

        RuleFor(x => x)
            .Must(x => x.TotalAmount == x.SubtotalAmount + x.VATAmount)
            .WithMessage("Total amount must equal subtotal amount plus VAT amount");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required")
            .Length(3).WithMessage("Currency code must be exactly 3 characters")
            .Matches("^[A-Za-z]{3}$").WithMessage("Currency code must be 3 letters (e.g., NGN, USD, GBP)");

        RuleFor(x => x.TransactionDate)
            .NotEmpty().WithMessage("Transaction date is required")
            .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Transaction date cannot be in the future");

        // For Expense: NumberOfItems, Items are required on update and must match
        When(x => x.BookkeepingType == BookkeepingType.Expense, () =>
        {
            RuleFor(x => x.NumberOfItems)
                .NotNull().WithMessage("Number of items is required for expense entries")
                .GreaterThan(0).WithMessage("Number of items must be greater than 0");

            RuleFor(x => x.Items)
                .NotNull().WithMessage("Items are required for expense entries")
                .Must(items => items != null && items.Count > 0)
                .WithMessage("At least one item is required for expense entries");

            RuleForEach(x => x.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.ItemName)
                    .NotEmpty().WithMessage("Item name is required")
                    .MaximumLength(200).WithMessage("Item name cannot exceed 200 characters");

                item.RuleFor(i => i.Amount)
                    .GreaterThan(0).WithMessage("Item amount must be greater than 0");
            });

            RuleFor(x => x)
                .Must(x => x.Items != null && x.NumberOfItems == x.Items.Count)
                .WithMessage("Number of items must match the count of items provided")
                .When(x => x.Items != null && x.Items.Count > 0 && x.NumberOfItems.HasValue);

            RuleFor(x => x)
                .Must(x => x.Items != null && x.SubtotalAmount == x.Items.Sum(i => i.Amount))
                .WithMessage("Subtotal amount must equal the sum of all item amounts")
                .When(x => x.Items != null && x.Items.Count > 0);
        });

        When(x => x.FileStream != null, () =>
        {
            RuleFor(x => x.FileName)
                .NotEmpty().WithMessage("File name is required when uploading a file");

            RuleFor(x => x.FileSizeInBytes)
                .GreaterThan(0).WithMessage("File size must be greater than 0")
                .LessThanOrEqualTo(5242880).WithMessage("File size must not exceed 5MB");
        });
    }
}

public class UpdateBookkeepingCommandHandler : IRequestHandler<UpdateBookkeepingCommand, BookkeepingResult>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly IBookkeepingItemRepository _bookkeepingItemRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IMediaRepository _mediaRepository;
    private readonly ICloudStorageService _cloudStorageService;
    private readonly IExchangeRateService _exchangeRateService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public UpdateBookkeepingCommandHandler(
        IBookkeepingRepository bookkeepingRepository,
        IBookkeepingItemRepository bookkeepingItemRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IMediaRepository mediaRepository,
        ICloudStorageService cloudStorageService,
        IExchangeRateService exchangeRateService,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _bookkeepingRepository = bookkeepingRepository;
        _bookkeepingItemRepository = bookkeepingItemRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _mediaRepository = mediaRepository;
        _cloudStorageService = cloudStorageService;
        _exchangeRateService = exchangeRateService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<BookkeepingResult> Handle(UpdateBookkeepingCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "UpdateBookkeeping: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var bookkeeping = await _bookkeepingRepository.GetByIdAsync(request.Id);
        if (bookkeeping == null)
        {
            throw new DomainException(
                userMessage: "Bookkeeping record not found",
                logMessage: $"Bookkeeping {request.Id} not found",
                errorCode: "BOOKKEEPING_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (bookkeeping.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to bookkeeping record",
                logMessage: $"User {userId} attempted to update Bookkeeping {request.Id}",
                errorCode: "UNAUTHORIZED_ACCESS",
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(bookkeeping.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: "Tax filing case not found",
                logMessage: $"TaxFilingCase {bookkeeping.TaxFilingCaseId} not found",
                errorCode: "TAX_FILING_CASE_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        request.BookkeepingType = bookkeeping.BookkeepingType;

        var currencyCode = request.Currency.ToUpperInvariant();

        bookkeeping.Category = request.Category.Trim();
        bookkeeping.Description = request.Description?.Trim();
        bookkeeping.NumberOfItems = request.NumberOfItems;
        bookkeeping.SubtotalAmount = request.SubtotalAmount;
        bookkeeping.VATAmount = request.VATAmount;
        bookkeeping.TotalAmount = request.TotalAmount;
        bookkeeping.Currency = currencyCode;
        bookkeeping.TransactionDate = request.TransactionDate;
        bookkeeping.SourceOfIncome = request.SourceOfIncome?.Trim();
        bookkeeping.CountryOfIncomeSource = request.CountryOfIncomeSource?.Trim();
        bookkeeping.ModifiedAt = DateTime.UtcNow;

        if (currencyCode != "NGN")
        {
            var rate = await _exchangeRateService.GetApplicableRateAsync(currencyCode, request.TransactionDate, cancellationToken);

            if (rate == null)
            {
                throw new DomainException(
                    userMessage: $"CBN exchange rate for {currencyCode} is not available. Please contact support or try again later.",
                    logMessage: $"Exchange rate not found for {currencyCode} on {request.TransactionDate:yyyy-MM-dd}",
                    errorCode: "EXCHANGE_RATE_NOT_FOUND",
                    statusCode: StatusCodes.UnprocessableEntityExceptionCode);
            }

            bookkeeping.ConversionRate = rate.CentralRate;
            bookkeeping.SubtotalAmountNaira = request.SubtotalAmount * rate.CentralRate;
            bookkeeping.VATAmountNaira = request.VATAmount * rate.CentralRate;
            bookkeeping.TotalAmountNaira = request.TotalAmount * rate.CentralRate;

            _logger.LogInfo("Applied CBN rate {CentralRate} for {Currency} on {Date} (rate date: {RateDate})",
                rate.CentralRate, currencyCode, request.TransactionDate, rate.RateDate);
        }
        else
        {
            bookkeeping.ConversionRate = 1;
            bookkeeping.SubtotalAmountNaira = request.SubtotalAmount;
            bookkeeping.VATAmountNaira = request.VATAmount;
            bookkeeping.TotalAmountNaira = request.TotalAmount;
        }

        // Handle items for Expense type - delete existing and create new
        var updatedItems = new List<BookkeepingItemResult>();
        if (bookkeeping.BookkeepingType == BookkeepingType.Expense && request.Items != null && request.Items.Count > 0)
        {
            await _bookkeepingItemRepository.DeleteByBookkeepingIdAsync(bookkeeping.Id, cancellationToken);

            var bookkeepingItems = request.Items.Select(item => new BookkeepingItem
            {
                Id = UUID.CreateVersion7(),
                BookkeepingId = bookkeeping.Id,
                ItemName = item.ItemName!.Trim(),
                Amount = item.Amount,
                IsDeductible = null,
                CreatedAt = DateTime.UtcNow
            }).ToList();

            await _bookkeepingItemRepository.CreateBulkAsync(bookkeepingItems);

            // Reset HasDeductibleItems when items are replaced
            bookkeeping.HasDeductibleItems = null;

            updatedItems = bookkeepingItems.Select(i => new BookkeepingItemResult
            {
                Id = i.Id,
                ItemName = i.ItemName,
                Amount = i.Amount,
                IsDeductible = i.IsDeductible
            }).ToList();
        }

        // Handle file upload - replace existing file if new one is provided
        string? fileUrl = null;
        if (request.FileStream != null && !string.IsNullOrEmpty(request.FileName))
        {
            try
            {
                // Delete existing file from Cloudinary and mark as deleted in DB
                var existingMedia = await _mediaRepository.FirstOrDefaultAsync(
                    m => m.BookkeepingId == bookkeeping.Id && !m.IsFileDeleted,
                    cancellationToken);

                if (existingMedia != null)
                {
                    // Delete from Cloudinary
                    if (!string.IsNullOrEmpty(existingMedia.CloudinaryPublicId))
                    {
                        var deleteSuccess = await _cloudStorageService.DeleteFileAsync(existingMedia.CloudinaryPublicId);
                        if (deleteSuccess)
                        {
                            _logger.LogInfo("Deleted old file from Cloudinary: {PublicId}", existingMedia.CloudinaryPublicId);
                        }
                        else
                        {
                            _logger.LogWarning("Failed to delete old file from Cloudinary: {PublicId}", existingMedia.CloudinaryPublicId);
                        }
                    }
                    existingMedia.IsFileDeleted = true;
                    await _mediaRepository.UpdateAsync(existingMedia);

                    _logger.LogInfo("Deleted existing media {MediaId} for bookkeeping {BookkeepingId}",
                        existingMedia.Id, bookkeeping.Id);
                }

                // Upload new file
                var folderPath = _cloudStorageService.BuildBookkeepingProofPath(
                    userId,
                    taxFilingCase.TaxYear,
                    bookkeeping.TaxFilingCaseId,
                    bookkeeping.Id);

                var uploadResult = await _cloudStorageService.UploadFileAsync(
                    request.FileStream,
                    request.FileName,
                    folderPath);

                if (uploadResult.Success)
                {
                    fileUrl = uploadResult.FileUrl;
                    var fileType = _cloudStorageService.DetermineFileType(request.FileName);

                    var newMedia = new Domain.Entities.Media
                    {
                        Id = UUID.CreateVersion7(),
                        FileUrl = uploadResult.FileUrl,
                        FileType = fileType,
                        BookkeepingId = bookkeeping.Id,
                        IsFileDeleted = false,
                        UploadedByUserId = userId,
                        OriginalFileName = request.FileName,
                        FileSizeInBytes = request.FileSizeInBytes,
                        StorageProvider = "Cloudinary",
                        CloudinaryPublicId = uploadResult.PublicId,
                        CreatedAt = DateTime.UtcNow
                    };

                    await _mediaRepository.CreateAsync(newMedia);
                    bookkeeping.IsFileUploaded = true;

                    _logger.LogInfo("New file uploaded for bookkeeping record: {BookkeepingId}", bookkeeping.Id);
                }
                else
                {
                    _logger.LogWarning("File upload failed for bookkeeping {BookkeepingId}: {Error}",
                        bookkeeping.Id, uploadResult.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("Error uploading file for bookkeeping {BookkeepingId}", ex, bookkeeping.Id);
            }
        }
        else if (bookkeeping.IsFileUploaded)
        {
            // No new file provided, get existing file URL
            var media = await _mediaRepository.FirstOrDefaultAsync(
                m => m.BookkeepingId == bookkeeping.Id && !m.IsFileDeleted,
                cancellationToken);
            fileUrl = media?.FileUrl;
        }

        await _bookkeepingRepository.UpdateAsync(bookkeeping);

        _logger.LogInfo("Bookkeeping {Id} record updated.", request.Id);

        await _auditService.LogWithPayloadAsync(
            bookkeeping.BookkeepingType == BookkeepingType.Inflow ? AuditActionTags.INCOME_BOOKKEEPING_UPDATED : AuditActionTags.EXPENSE_BOOKKEEPING_UPDATED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Information);

        return new BookkeepingResult
        {
            Id = bookkeeping.Id,
            BookkeepingType = bookkeeping.BookkeepingType,
            Category = bookkeeping.Category,
            Description = bookkeeping.Description,
            Currency = bookkeeping.Currency,
            SubtotalAmount = bookkeeping.SubtotalAmount,
            VATAmount = bookkeeping.VATAmount,
            TotalAmount = bookkeeping.TotalAmount,
            ConversionRate = bookkeeping.ConversionRate,
            SubtotalAmountNaira = bookkeeping.SubtotalAmountNaira,
            VATAmountNaira = bookkeeping.VATAmountNaira,
            TotalAmountNaira = bookkeeping.TotalAmountNaira,
            TransactionDate = bookkeeping.TransactionDate,
            SourceOfIncome = bookkeeping.SourceOfIncome,
            CountryOfIncomeSource = bookkeeping.CountryOfIncomeSource,
            HasDeductibleItems = bookkeeping.HasDeductibleItems,
            IsReconciled = bookkeeping.IsReconciled,
            IsFileUploaded = bookkeeping.IsFileUploaded,
            FileUrl = fileUrl,
            NumberOfItems = bookkeeping.NumberOfItems,
            Items = updatedItems.Count > 0 ? updatedItems : null,
            CreatedAt = bookkeeping.CreatedAt,
            ModifiedAt = bookkeeping.ModifiedAt
        };
    }
}
