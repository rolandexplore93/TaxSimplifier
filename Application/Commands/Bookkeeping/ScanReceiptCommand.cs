using Application.Common.Logging;
using Application.DTOs.TaxReturn;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Bookkeeping;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.TaxReturns)]
public class ScanReceiptCommand : IRequest<ScannedReceiptResult>
{
    [Required]
    public Guid TaxFilingCaseId { get; set; }

    [Required]
    public BookkeepingType BookkeepingType { get; set; }

    public Stream FileStream { get; set; } = null!;
    public string FileName { get; set; } = null!;
    public long FileSizeInBytes { get; set; }

    [JsonIgnore]
    public Guid UserId { get; set; }
}

public class ScanReceiptCommandValidator : AbstractValidator<ScanReceiptCommand>
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".pdf"
    };

    public ScanReceiptCommandValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty().WithMessage("Tax filing case ID is required");

        RuleFor(x => x.BookkeepingType)
            .IsInEnum().WithMessage("Invalid bookkeeping type");

        RuleFor(x => x.FileStream)
            .NotNull().WithMessage("A receipt/proof of transaction file is required");

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("File name is required")
            .Must(name => AllowedExtensions.Contains(Path.GetExtension(name)))
            .WithMessage("Unsupported file format. Allowed: JPG, PNG, WEBP, PDF");

        RuleFor(x => x.FileSizeInBytes)
            .GreaterThan(0).WithMessage("File is empty")
            .LessThanOrEqualTo(5242880).WithMessage("File size must not exceed 5MB");
    }
}

public class ScanReceiptCommandHandler : IRequestHandler<ScanReceiptCommand, ScannedReceiptResult>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly IBookkeepingEntitlementService _entitlementService;
    private readonly IReceiptScannerFactory _receiptScannerFactory;
    private readonly IImagePreprocessingService _preprocessor;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;

    public ScanReceiptCommandHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IFeatureEntitlementRepository featureEntitlementRepository,
        IBookkeepingEntitlementService entitlementService,
        IReceiptScannerFactory receiptScannerFactory,
        IImagePreprocessingService preprocessor,
        ICurrentUserService currentUserService,
        ILoggerManager logger)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _featureEntitlementRepository = featureEntitlementRepository;
        _entitlementService = entitlementService;
        _receiptScannerFactory = receiptScannerFactory;
        _preprocessor = preprocessor;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<ScannedReceiptResult> Handle(ScanReceiptCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "ScanReceipt: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        // Verify ownership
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
                logMessage: $"User {userId} attempted to scan receipt for TaxFilingCase {request.TaxFilingCaseId}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }

        // Check entitlement before calling OpenAI to avoid burning API cost for users at their limit
        await _entitlementService.ValidateAsync(taxFilingCase.SubscriptionId, request.TaxFilingCaseId, request.BookkeepingType, EntryMethod.AIAssisted);

        // Validate file content type (not just extension)
        if (!_preprocessor.IsSupported(request.FileName, request.FileStream))
        {
            throw new DomainException(
                userMessage: "The uploaded file is not a valid image or PDF. Please upload a JPG, PNG, WEBP, or PDF file.",
                logMessage: $"File content validation failed for {request.FileName}",
                errorCode: ErrorCodes.UnsupportedFileFormat,
                statusCode: StatusCodes.BadRequest);
        }

        // Call AI scanner
        ScannedReceiptResult result;
        try
        {
            var scanner = _receiptScannerFactory.GetScanner();
            result = await scanner.ScanReceiptAsync(request.FileStream, request.FileName, cancellationToken);
        }
        catch (TimeoutException ex)
        {
            _logger.LogError("Receipt scan timed out for TaxFilingCase {TaxFilingCaseId}", ex, request.TaxFilingCaseId);
            throw new DomainException(
                userMessage: "Receipt processing timed out. Please try again.",
                logMessage: $"OpenAI timeout for TaxFilingCase {request.TaxFilingCaseId}",
                errorCode: ErrorCodes.ReceiptScanTimeout,
                statusCode: StatusCodes.RequestTimeout);
        }
        catch (Exception ex) when (ex is not DomainException)
        {
            _logger.LogError("Receipt scan failed for TaxFilingCase {TaxFilingCaseId}", ex, request.TaxFilingCaseId);
            throw new DomainException(
                userMessage: "Failed to process the receipt. Please try again or use manual bookkeeping documentation option.",
                logMessage: $"Receipt scan error: {ex.Message}",
                errorCode: ErrorCodes.ReceiptScanFailed,
                statusCode: StatusCodes.InternalServerError);
        }

        // CRITICAL: Increment usage count AFTER OpenAI call (cost already incurred even if user cancels)
        try
        {
            var entitlement = await _featureEntitlementRepository.GetByTaxFilingCaseAndFeatureTrackedAsync(request.TaxFilingCaseId, FeatureKey.BookkeepingUpload);
            if (entitlement != null)
            {
                entitlement.UsedCount += 1;
                await _featureEntitlementRepository.UpdateAsync(entitlement);
                _logger.LogInfo("UserId {UserId}: Incremented BookkeepingUpload usage for TaxFilingCase {TaxFilingCaseId}: {UsedCount}", userId, request.TaxFilingCaseId, entitlement.UsedCount);
            }
        }
        catch (Exception ex)
        {
            // Log but don't fail the scan — the user should still get their result
            _logger.LogError("Failed to increment usage count for TaxFilingCase {TaxFilingCaseId}", ex, request.TaxFilingCaseId);
        }

        _logger.LogInfo("UserId {UserId}: Receipt scanned for TaxFilingCase {TaxFilingCaseId}: Valid={IsValid}, LowConfidence={IsLowConfidence}, Tokens={Tokens}", userId, request.TaxFilingCaseId, result.IsValid, result.IsLowConfidence, result.TokensUsed);
        return result;
    }

}
