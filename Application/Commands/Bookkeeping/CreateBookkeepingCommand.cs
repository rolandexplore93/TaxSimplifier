using Application.Common.Logging;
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

[Authorize(AuthorizationMethod.Write, AuthorizationResource.TaxReturns)]
public class CreateBookkeepingCommand : IRequest<BookkeepingResult>
{
    [Required]
    public Guid TaxFilingCaseId { get; set; }

    [Required]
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

    /// <summary>
    /// List of items for bookkeeping record. Required for Expense type.
    /// </summary>
    public List<BookkeepingItemInput>? Items { get; set; }

    public Stream? FileStream { get; set; }
    public string? FileName { get; set; }
    public long? FileSizeInBytes { get; set; }

    [JsonIgnore]
    public Guid UserId { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class BookkeepingItemInput
{
    [Required]
    [MaxLength(200)]
    public string? ItemName { get; set; }

    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }
}

public class BookkeepingResult
{
    public Guid Id { get; set; }
    public BookkeepingType BookkeepingType { get; set; }
    public string Category { get; set; }
    public string? Description { get; set; }
    public string Currency { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal VATAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal? ConversionRate { get; set; }
    public decimal? SubtotalAmountNaira { get; set; }
    public decimal? VATAmountNaira { get; set; }
    public decimal? TotalAmountNaira { get; set; }
    public DateTime TransactionDate { get; set; }
    public string? SourceOfIncome { get; set; }
    public string? CountryOfIncomeSource { get; set; }
    public bool? HasDeductibleItems { get; set; }
    public bool? IsReconciled { get; set; }
    public bool IsFileUploaded { get; set; }
    public string? FileUrl { get; set; }
    public int? NumberOfItems { get; set; }
    public List<BookkeepingItemResult>? Items { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}

public class BookkeepingItemResult
{
    public Guid Id { get; set; }
    public string? ItemName { get; set; }
    public decimal Amount { get; set; }
    public bool? IsDeductible { get; set; }
}

public class CreateBookkeepingCommandValidator : AbstractValidator<CreateBookkeepingCommand>
{
    public CreateBookkeepingCommandValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty().WithMessage("Tax filing case ID is required");

        RuleFor(x => x.BookkeepingType)
            .IsInEnum().WithMessage("Invalid bookkeeping type");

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

        // For Expense: NumberOfItems, Items are required and must match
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

public class CreateBookkeepingCommandHandler : IRequestHandler<CreateBookkeepingCommand, BookkeepingResult>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly IBookkeepingItemRepository _bookkeepingItemRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly IMediaRepository _mediaRepository;
    private readonly ICloudStorageService _cloudStorageService;
    private readonly IExchangeRateService _exchangeRateService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public CreateBookkeepingCommandHandler(
        IBookkeepingRepository bookkeepingRepository,
        IBookkeepingItemRepository bookkeepingItemRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IFeatureEntitlementRepository featureEntitlementRepository,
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
        _featureEntitlementRepository = featureEntitlementRepository;
        _mediaRepository = mediaRepository;
        _cloudStorageService = cloudStorageService;
        _exchangeRateService = exchangeRateService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<BookkeepingResult> Handle(CreateBookkeepingCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "CreateBookkeeping: User ID is null",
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

        await ValidateFeatureEntitlementAsync(taxFilingCase.SubscriptionId, request.TaxFilingCaseId, request.BookkeepingType);

        var currencyCode = request.Currency.ToUpperInvariant();

        var bookkeeping = new Domain.Entities.Bookkeeping
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            TaxFilingCaseId = request.TaxFilingCaseId,
            BookkeepingType = request.BookkeepingType,
            Category = request.Category.Trim(),
            Description = request.Description?.Trim(),
            NumberOfItems = request.NumberOfItems,
            SubtotalAmount = request.SubtotalAmount,
            VATAmount = request.VATAmount,
            TotalAmount = request.TotalAmount,
            Currency = currencyCode,
            TransactionDate = request.TransactionDate,
            SourceOfIncome = request.SourceOfIncome?.Trim(),
            CountryOfIncomeSource = request.CountryOfIncomeSource?.Trim(),
            HasDeductibleItems = null,
            IsReconciled = null,
            IsFileUploaded = request.FileStream != null,
            CreatedAt = DateTime.UtcNow
        };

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

        await _bookkeepingRepository.CreateAsync(bookkeeping);

        // Create bookkeeping items for Expense type
        var createdItems = new List<BookkeepingItemResult>();
        if (request.BookkeepingType == BookkeepingType.Expense && request.Items != null && request.Items.Count > 0)
        {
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

            createdItems = bookkeepingItems.Select(i => new BookkeepingItemResult
            {
                Id = i.Id,
                ItemName = i.ItemName,
                Amount = i.Amount,
                IsDeductible = i.IsDeductible
            }).ToList();
        }

        // Upload file if provided (optional)
        string? fileUrl = null;
        if (request.FileStream != null && !string.IsNullOrEmpty(request.FileName))
        {
            try
            {
                var folderPath = _cloudStorageService.BuildBookkeepingProofPath(
                    userId,
                    taxFilingCase.TaxYear,
                    request.TaxFilingCaseId,
                    bookkeeping.Id);

                var uploadResult = await _cloudStorageService.UploadFileAsync(
                    request.FileStream,
                    request.FileName,
                    folderPath);

                if (uploadResult.Success)
                {
                    fileUrl = uploadResult.FileUrl;
                    var fileType = _cloudStorageService.DetermineFileType(request.FileName);

                    var media = new Domain.Entities.Media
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

                    await _mediaRepository.CreateAsync(media);

                    _logger.LogInfo("File uploaded for bookkeeping record: {BookkeepingId}", bookkeeping.Id);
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
                // Don't fail the entire operation if file upload fails
            }
        }

        _logger.LogInfo("Bookkeeping record created: {Id} for TaxFilingCase {TaxFilingCaseId}",
            bookkeeping.Id, request.TaxFilingCaseId);

        await _auditService.LogWithPayloadAsync(
            request.BookkeepingType == BookkeepingType.Inflow ? AuditActionTags.INCOME_BOOKKEEPING_ADDED : AuditActionTags.EXPENSE_BOOKKEEPING_ADDED,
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
            Items = createdItems.Count > 0 ? createdItems : null,
            CreatedAt = bookkeeping.CreatedAt,
            ModifiedAt = bookkeeping.ModifiedAt
        };
    }

    private async Task ValidateFeatureEntitlementAsync(Guid subscriptionId, Guid taxFilingCaseId, BookkeepingType type)
    {
        var entitlement = await _featureEntitlementRepository.GetBySubscriptionAndFeatureAsync(
            subscriptionId,
            FeatureKey.DocumentUpload);

        if (entitlement == null || !entitlement.IsEnabled)
        {
            throw new DomainException(
                userMessage: "You do not have permission to upload bookkeeping records",
                logMessage: $"User does not have DocumentUpload entitlement for subscription {subscriptionId}",
                errorCode: "FEATURE_NOT_ENTITLED",
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        if (entitlement.UsageLimit.HasValue)
        {
            var currentCount = await _bookkeepingRepository.GetRecordCountByTaxFilingCaseAsync(taxFilingCaseId, type);

            var limitPerType = entitlement.UsageLimit.Value / 2;

            if (currentCount >= limitPerType)
            {
                var typeName = type == BookkeepingType.Inflow ? "income" : "expense";
                throw new DomainException(
                    userMessage: $"You have reached your {typeName} upload limit of {limitPerType} records for your current plan",
                    logMessage: $"User exceeded {type} upload limit: {currentCount}/{limitPerType}",
                    errorCode: "UPLOAD_LIMIT_EXCEEDED",
                    statusCode: StatusCodes.ForbiddenExceptionCode);
            }
        }
    }
}
