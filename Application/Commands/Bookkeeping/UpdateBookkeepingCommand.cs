using Application.Common.Logging;
using Application.DTOs.TaxReturn;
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

    [MaxLength(50)]
    public string? Category { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? SubtotalAmount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? VATAmount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? TotalAmount { get; set; }

    [StringLength(3, MinimumLength = 3)]
    public string? Currency { get; set; }

    public DateTime? TransactionDate { get; set; }

    [MaxLength(100)]
    public string? SourceOfIncome { get; set; }

    [MaxLength(50)]
    public string? CountryOfIncomeSource { get; set; }

    public PaymentMethod? PaymentMethod { get; set; }

    [MaxLength(200)]
    public string? Vendor { get; set; }

    [Range(1, int.MaxValue)]
    public int? NumberOfItems { get; set; }

    public List<BookkeepingItemInput>? Items { get; set; }

    public Stream? FileStream { get; set; }
    public string? FileName { get; set; }
    public long? FileSizeInBytes { get; set; }
}

public class UpdateBookkeepingCommandValidator : AbstractValidator<UpdateBookkeepingCommand>
{
    public UpdateBookkeepingCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Bookkeeping ID is required");

        RuleFor(x => x.Category)
            .MaximumLength(50)
            .When(x => x.Category != null);

        RuleFor(x => x.Description)
            .MaximumLength(500)
            .When(x => x.Description != null);

        // If any amount field is provided, all three must be provided
        When(x => x.SubtotalAmount.HasValue || x.VATAmount.HasValue || x.TotalAmount.HasValue, () =>
        {
            RuleFor(x => x.SubtotalAmount)
                .NotNull().WithMessage("SubtotalAmount is required when updating amounts")
                .GreaterThanOrEqualTo(0).WithMessage("Subtotal amount must be >= 0");

            RuleFor(x => x.VATAmount)
                .NotNull().WithMessage("VATAmount is required when updating amounts")
                .GreaterThanOrEqualTo(0).WithMessage("VAT amount must be >= 0");

            RuleFor(x => x.TotalAmount)
                .NotNull().WithMessage("TotalAmount is required when updating amounts")
                .GreaterThanOrEqualTo(0).WithMessage("Total amount must be >= 0");

            RuleFor(x => x)
                .Must(x => x.TotalAmount == x.SubtotalAmount + x.VATAmount)
                .WithMessage("Total amount must equal subtotal amount plus VAT amount");
        });

        RuleFor(x => x.Currency)
            .Length(3).WithMessage("Currency code must be exactly 3 characters")
            .Matches("^[A-Za-z]{3}$").WithMessage("Currency code must be 3 letters (e.g., NGN, USD, GBP)")
            .When(x => x.Currency != null);

        RuleFor(x => x.TransactionDate)
            .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Transaction date cannot be in the future")
            .When(x => x.TransactionDate.HasValue);

        RuleFor(x => x.PaymentMethod)
            .IsInEnum().WithMessage("Invalid payment method")
            .When(x => x.PaymentMethod.HasValue);

        RuleFor(x => x.Vendor)
            .MaximumLength(200).WithMessage("Vendor name cannot exceed 200 characters");

        // Items validation when provided
        When(x => x.Items != null && x.Items.Count > 0, () =>
        {
            RuleForEach(x => x.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.ItemName)
                    .NotEmpty().WithMessage("Item name is required")
                    .MaximumLength(200).WithMessage("Item name cannot exceed 200 characters");

                item.RuleFor(i => i.Amount)
                    .GreaterThan(0).WithMessage("Item amount must be greater than 0");
            });

            RuleFor(x => x)
                .Must(x => x.NumberOfItems == x.Items!.Count)
                .When(x => x.NumberOfItems.HasValue)
                .WithMessage("Number of items must match the count of items provided");

            RuleFor(x => x)
                .Must(x => x.SubtotalAmount == x.Items!.Sum(i => i.Amount))
                .When(x => x.SubtotalAmount.HasValue)
                .WithMessage("Subtotal amount must equal the sum of all item amounts");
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
            userMessage: UserMessages.Unauthenticated,
            logMessage: "UpdateBookkeeping: User ID is null",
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
        if (bookkeeping.UserId != userId)
        {
            throw new DomainException(
                userMessage: UserMessages.AccessDenied,
                logMessage: $"Access Denied! User {userId} attempted to update Bookkeeping {request.Id}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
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

        // Require new receipt when amounts change on a record that already has one
        var isAmountChange = request.SubtotalAmount.HasValue || request.VATAmount.HasValue || request.TotalAmount.HasValue;
        if (isAmountChange && bookkeeping.IsFileUploaded && request.FileStream == null)
        {
            throw new DomainException(
                userMessage: "A new receipt is required when updating amounts on a record that already has a receipt",
                logMessage: $"Amount change attempted on bookkeeping {request.Id} with existing receipt but no new file provided",
                errorCode: ErrorCodes.ValidationFailed,
                statusCode: StatusCodes.BadRequest);
        }

        // Update only provided fields
        if (!string.IsNullOrWhiteSpace(request.Category))
            bookkeeping.Category = request.Category.Trim();

        if (request.Description != null)
            bookkeeping.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();

        if (request.SubtotalAmount.HasValue)
            bookkeeping.SubtotalAmount = request.SubtotalAmount.Value;

        if (request.VATAmount.HasValue)
            bookkeeping.VATAmount = request.VATAmount.Value;

        if (request.TotalAmount.HasValue)
            bookkeeping.TotalAmount = request.TotalAmount.Value;

        var currencyChanged = !string.IsNullOrWhiteSpace(request.Currency);
        if (currencyChanged)
            bookkeeping.Currency = request.Currency!.ToUpperInvariant();

        if (request.TransactionDate.HasValue)
            bookkeeping.TransactionDate = request.TransactionDate.Value;

        if (request.SourceOfIncome != null)
            bookkeeping.SourceOfIncome = string.IsNullOrWhiteSpace(request.SourceOfIncome) ? null : request.SourceOfIncome.Trim();

        if (request.CountryOfIncomeSource != null)
            bookkeeping.CountryOfIncomeSource = string.IsNullOrWhiteSpace(request.CountryOfIncomeSource) ? null : request.CountryOfIncomeSource.Trim();

        if (request.PaymentMethod.HasValue)
            bookkeeping.PaymentMethod = request.PaymentMethod;

        if (request.Vendor != null)
            bookkeeping.Vendor = string.IsNullOrWhiteSpace(request.Vendor) ? null : request.Vendor.Trim();

        if (request.NumberOfItems.HasValue)
            bookkeeping.NumberOfItems = request.NumberOfItems;

        bookkeeping.ModifiedAt = DateTime.UtcNow;

        // Recalculate Naira equivalents if any financial field changed
        if (isAmountChange || currencyChanged || request.TransactionDate.HasValue)
        {
            if (bookkeeping.Currency != "NGN")
            {
                var rate = await _exchangeRateService.GetApplicableRateAsync(bookkeeping.Currency, bookkeeping.TransactionDate, cancellationToken);

                if (rate == null)
                {
                    throw new DomainException(
                        userMessage: $"CBN exchange rate for {bookkeeping.Currency} is not available. Please contact support or try again later.",
                        logMessage: $"Exchange rate not found for {bookkeeping.Currency} on {bookkeeping.TransactionDate:yyyy-MM-dd}",
                        errorCode: ErrorCodes.ResourceNotFound,
                        statusCode: StatusCodes.UnprocessableEntity);
                }

                bookkeeping.ConversionRate = rate.CentralRate;
                bookkeeping.SubtotalAmountNaira = bookkeeping.SubtotalAmount * rate.CentralRate;
                bookkeeping.VATAmountNaira = bookkeeping.VATAmount * rate.CentralRate;
                bookkeeping.TotalAmountNaira = bookkeeping.TotalAmount * rate.CentralRate;
            }
            else
            {
                bookkeeping.ConversionRate = 1;
                bookkeeping.SubtotalAmountNaira = bookkeeping.SubtotalAmount;
                bookkeeping.VATAmountNaira = bookkeeping.VATAmount;
                bookkeeping.TotalAmountNaira = bookkeeping.TotalAmount;
            }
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
                // Delete existing file from cloud storage and remove from DB
                var existingMedia = await _mediaRepository.FirstOrDefaultAsync(m => m.BookkeepingId == bookkeeping.Id, cancellationToken);
                if (existingMedia != null)
                {
                    if (!string.IsNullOrEmpty(existingMedia.CloudPublicId))
                    {
                        var deleteSuccess = await _cloudStorageService.DeleteFileAsync(existingMedia.CloudPublicId);
                        if (deleteSuccess)
                        {
                            _logger.LogInfo("Deleted old file from cloud storage: {PublicId}", existingMedia.CloudPublicId);
                        }
                        else
                        {
                            _logger.LogWarning("Failed to delete old file from cloud storage: {PublicId}", existingMedia.CloudPublicId);
                        }
                    }
                    await _mediaRepository.DeleteAsync(existingMedia);
                    _logger.LogInfo("Deleted file {FileId} for bookkeeping {BookkeepingId}", existingMedia.Id, bookkeeping.Id);
                }

                // Upload new file
                var folderPath = _cloudStorageService.BuildBookkeepingProofPath(userId, taxFilingCase.TaxYear, bookkeeping.TaxFilingCaseId, bookkeeping.Id);
                var uploadResult = await _cloudStorageService.UploadFileAsync(request.FileStream, request.FileName, folderPath);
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
                        UploadedByUserId = userId,
                        OriginalFileName = request.FileName,
                        FileSizeInBytes = request.FileSizeInBytes,
                        StorageProvider = _cloudStorageService.ProviderName,
                        CloudPublicId = uploadResult.PublicId,
                        CreatedAt = DateTime.UtcNow
                    };

                    await _mediaRepository.CreateAsync(newMedia);
                    bookkeeping.IsFileUploaded = true;
                    _logger.LogInfo("New file uploaded for bookkeeping record: {BookkeepingId}", bookkeeping.Id);
                }
                else
                {
                    _logger.LogWarning("File upload failed for bookkeeping {BookkeepingId}: {Error}", bookkeeping.Id, uploadResult.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("Error uploading file for bookkeeping {BookkeepingId}", ex, bookkeeping.Id);
            }
        }
        else if (bookkeeping.IsFileUploaded)
        {
            var media = await _mediaRepository.FirstOrDefaultAsync(m => m.BookkeepingId == bookkeeping.Id, cancellationToken);
            fileUrl = media?.FileUrl;
        }

        await _bookkeepingRepository.UpdateAsync(bookkeeping);
        _logger.LogInfo("Bookkeeping {Id} record updated.", request.Id);

        await _auditService.LogWithPayloadAsync(
            bookkeeping.BookkeepingType == BookkeepingType.Inflow ? AuditActionTags.INCOME_UPDATED : AuditActionTags.EXPENSE_UPDATED,
            userId,
            userContext.Email,
            userContext.Roles,
            userContext.IpAddress,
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
            PaymentMethod = bookkeeping.PaymentMethod?.ToString(),
            Vendor = bookkeeping.Vendor,
            HasDeductibleItems = bookkeeping.HasDeductibleItems,
            IsReconciled = bookkeeping.IsReconciled,
            BookkeepingEntryStatus = bookkeeping.BookkeepingEntryStatus.ToString(),
            IsFileUploaded = bookkeeping.IsFileUploaded,
            FileUrl = fileUrl,
            NumberOfItems = bookkeeping.NumberOfItems,
            Items = updatedItems.Count > 0 ? updatedItems : null,
            CreatedAt = bookkeeping.CreatedAt,
            ModifiedAt = bookkeeping.ModifiedAt
        };
    }
}
