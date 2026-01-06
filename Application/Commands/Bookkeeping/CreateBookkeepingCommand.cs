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
public class CreateBookkeepingCommand : IRequest<CreateBookkeepingResult>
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
    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "NGN";

    [Required]
    public DateTime TransactionDate { get; set; }

    [MaxLength(100)]
    public string? SourceOfIncome { get; set; }

    [MaxLength(50)]
    public string? CountryOfIncomeSource { get; set; }

    public Stream? FileStream { get; set; }
    public string? FileName { get; set; }
    public long? FileSizeInBytes { get; set; }

    [JsonIgnore]
    public Guid UserId { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class CreateBookkeepingResult
{
    public Guid Id { get; set; }
    public BookkeepingType BookkeepingType { get; set; }
    public string Category { get; set; }
    public string Currency { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal VATAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal? ConversionRate { get; set; }
    public decimal? SubtotalAmountNaira { get; set; }
    public decimal? VATAmountNaira { get; set; }
    public decimal? TotalAmountNaira { get; set; }
    public DateTime TransactionDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsFileUploaded { get; set; }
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

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required")
            .Length(3).WithMessage("Currency code must be exactly 3 characters")
            .Matches("^[A-Za-z]{3}$").WithMessage("Currency code must be 3 letters (e.g., NGN, USD, GBP)");

        RuleFor(x => x.TransactionDate)
            .NotEmpty().WithMessage("Transaction date is required")
            .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Transaction date cannot be in the future");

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

public class CreateBookkeepingCommandHandler : IRequestHandler<CreateBookkeepingCommand, CreateBookkeepingResult>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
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
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _featureEntitlementRepository = featureEntitlementRepository;
        _mediaRepository = mediaRepository;
        _cloudStorageService = cloudStorageService;
        _exchangeRateService = exchangeRateService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<CreateBookkeepingResult> Handle(CreateBookkeepingCommand request, CancellationToken cancellationToken)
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

        var totalAmount = request.SubtotalAmount + request.VATAmount;
        var currencyCode = request.Currency.ToUpperInvariant();

        var bookkeeping = new Domain.Entities.Bookkeeping
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            TaxFilingCaseId = request.TaxFilingCaseId,
            BookkeepingType = request.BookkeepingType,
            Category = request.Category.Trim(),
            Description = request.Description?.Trim(),
            SubtotalAmount = request.SubtotalAmount,
            VATAmount = request.VATAmount,
            TotalAmount = totalAmount,
            Currency = currencyCode,
            TransactionDate = request.TransactionDate,
            SourceOfIncome = request.SourceOfIncome?.Trim(),
            CountryOfIncomeSource = request.CountryOfIncomeSource?.Trim(),
            IsDeductible = null,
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
            bookkeeping.TotalAmountNaira = totalAmount * rate.CentralRate;

            _logger.LogInfo("Applied CBN rate {CentralRate} for {Currency} on {Date} (rate date: {RateDate})",
                rate.CentralRate, currencyCode, request.TransactionDate, rate.RateDate);
        }
        else
        {
            bookkeeping.ConversionRate = 1;
            bookkeeping.SubtotalAmountNaira = request.SubtotalAmount;
            bookkeeping.VATAmountNaira = request.VATAmount;
            bookkeeping.TotalAmountNaira = totalAmount;
        }

        await _bookkeepingRepository.CreateAsync(bookkeeping);

        // Upload file if provided (optional)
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

        await _auditService.LogAsync(
            request.BookkeepingType == BookkeepingType.Inflow ? AuditActionTags.INCOME_BOOKKEEPING_ADDED : AuditActionTags.EXPENSE_BOOKKEEPING_ADDED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            $"Bookkeeping {request.BookkeepingType} record created: {bookkeeping.Id}",
            AuditSeverity.Information);

        return new CreateBookkeepingResult
        {
            Id = bookkeeping.Id,
            BookkeepingType = bookkeeping.BookkeepingType,
            Category = bookkeeping.Category,
            Currency = bookkeeping.Currency,
            SubtotalAmount = bookkeeping.SubtotalAmount,
            VATAmount = bookkeeping.VATAmount,
            TotalAmount = bookkeeping.TotalAmount,
            ConversionRate = bookkeeping.ConversionRate,
            SubtotalAmountNaira = bookkeeping.SubtotalAmountNaira,
            VATAmountNaira = bookkeeping.VATAmountNaira,
            TotalAmountNaira = bookkeeping.TotalAmountNaira,
            TransactionDate = bookkeeping.TransactionDate,
            CreatedAt = bookkeeping.CreatedAt,
            IsFileUploaded = bookkeeping.IsFileUploaded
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
