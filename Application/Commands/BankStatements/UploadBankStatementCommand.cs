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

namespace Application.Commands.BankStatements;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.BankStatements, AllowOwnerAccess = true)]
public class UploadBankStatementCommand : IRequest<Unit>
{
    [Required]
    public Guid TaxFilingCaseId { get; set; }

    [Required]
    public Month Month { get; set; }

    [Required]
    [Range(2020, 2100)]
    public int Year { get; set; }

    [Required]
    [MaxLength(100)]
    public string BankName { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string AccountNumber { get; set; } = string.Empty;

    [JsonIgnore]
    public Stream? FileStream { get; set; }

    [JsonIgnore]
    public string? FileName { get; set; }

    [JsonIgnore]
    public long? FileSizeInBytes { get; set; }
}

public class UploadBankStatementCommandValidator : AbstractValidator<UploadBankStatementCommand>
{
    public UploadBankStatementCommandValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty().WithMessage("Tax filing case ID is required");

        RuleFor(x => x.Month)
            .IsInEnum().WithMessage("Invalid month");

        RuleFor(x => x.Year)
            .InclusiveBetween(2020, DateTime.UtcNow.Year + 1).WithMessage("Year must be between 2020 and next year");

        RuleFor(x => x.BankName)
            .NotEmpty().WithMessage("Bank name is required")
            .MaximumLength(100);

        RuleFor(x => x.AccountNumber)
            .NotEmpty().WithMessage("Account number is required")
            .MaximumLength(20);

        RuleFor(x => x.FileStream)
            .NotNull().WithMessage("File is required");

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("File name is required");

        RuleFor(x => x.FileSizeInBytes)
            .GreaterThan(0).WithMessage("File size must be greater than 0")
            .LessThanOrEqualTo(10485760).WithMessage("File size must not exceed 10MB")
            .When(x => x.FileSizeInBytes.HasValue);
    }
}

public class UploadBankStatementCommandHandler : IRequestHandler<UploadBankStatementCommand, Unit>
{
    private readonly IBankStatementRepository _bankStatementRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly ICloudStorageService _cloudStorageService;
    private readonly IFileEncryptionService _fileEncryptionService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public UploadBankStatementCommandHandler(
        IBankStatementRepository bankStatementRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IFeatureEntitlementRepository featureEntitlementRepository,
        ICloudStorageService cloudStorageService,
        IFileEncryptionService fileEncryptionService,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _bankStatementRepository = bankStatementRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _featureEntitlementRepository = featureEntitlementRepository;
        _cloudStorageService = cloudStorageService;
        _fileEncryptionService = fileEncryptionService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<Unit> Handle(UploadBankStatementCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "UploadBankStatement: User ID is null",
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

        // Validate feature entitlement for bank statement upload
        var entitlement = await _featureEntitlementRepository.GetByTaxFilingCaseAndFeatureTrackedAsync(request.TaxFilingCaseId, FeatureKey.BankStatementUpload, cancellationToken);
        if (entitlement == null || !entitlement.IsEnabled)
        {
            throw new DomainException(
                userMessage: "Bank statement upload is not available on your current plan. Please upgrade your plan to upload bank statements.",
                logMessage: $"User {userId} does not have BankStatementUpload entitlement for TaxFilingCase {request.TaxFilingCaseId}",
                errorCode: ErrorCodes.FeatureNotEntitled,
                statusCode: StatusCodes.Forbidden);
        }

        if (entitlement.UsageLimit.HasValue && entitlement.UsedCount >= entitlement.UsageLimit.Value)
        {
            throw new DomainException(
                userMessage: $"You have reached your bank statement upload limit of {entitlement.UsageLimit.Value} for your current plan. Please upgrade to upload more bank statements.",
                logMessage: $"User {userId} exceeded bank statement upload limit: {entitlement.UsedCount}/{entitlement.UsageLimit.Value} for TaxFilingCase {request.TaxFilingCaseId}",
                errorCode: ErrorCodes.UploadLimitExceeded,
                statusCode: StatusCodes.Forbidden);
        }

        // Validate: user must not upload for current or future months.
        // A month's statement can only be uploaded after that month has fully concluded.
        var monthName = request.Month.ToString();
        var now = DateTime.UtcNow;
        var requestedMonthInt = (int)request.Month;

        if (request.Year > now.Year)
        {
            throw new DomainException(
                userMessage: $"You cannot upload bank statements for a future year ({request.Year}). Please wait until the month has concluded.",
                logMessage: $"User {userId} attempted to upload bank statement for future year {request.Year}",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: StatusCodes.BadRequest);
        }
        if (request.Year == now.Year && requestedMonthInt >= now.Month)
        {
            throw new DomainException(
                userMessage: $"{monthName} {request.Year} has not concluded yet. You can only upload bank statements for completed months.",
                logMessage: $"User {userId} attempted to upload bank statement for current/future month {monthName}/{request.Year}",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: StatusCodes.BadRequest);
        }
        // Validate: the requested month/year must fall within the tax filing case's tax year
        if (request.Year != taxFilingCase.TaxYear)
        {
            throw new DomainException(
                userMessage: $"Bank statements must match the tax year ({taxFilingCase.TaxYear}) of this tax filing case.",
                logMessage: $"User {userId} attempted to upload bank statement for year {request.Year} on TaxFilingCase {request.TaxFilingCaseId} with TaxYear {taxFilingCase.TaxYear}",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: StatusCodes.BadRequest);
        }

        // Check for duplicate: same BankName + AccountNumber + Month + Year
        var existing = await _bankStatementRepository.GetByTaxFilingCaseBankAccountAndMonthYearAsync(request.TaxFilingCaseId, request.BankName.Trim(), request.AccountNumber.Trim(), monthName, request.Year);
        if (existing != null)
        {
            throw new DomainException(
                userMessage: $"A bank statement for {request.BankName} (Account: {request.AccountNumber}) has already been uploaded for {monthName} {request.Year}. If this statement is wrong, please email us asap.",
                logMessage: $"Duplicate bank statement upload attempt for {request.BankName} Account {request.AccountNumber}, {monthName}/{request.Year}",
                errorCode: ErrorCodes.ResourceAlreadyExists,
                statusCode: StatusCodes.Conflict);
        }

        var folderPath = _cloudStorageService.BuildBankStatementPath(userId, taxFilingCase.TaxYear, request.TaxFilingCaseId);
        var encryptedStream = await _fileEncryptionService.EncryptAsync(request.FileStream!);
        var uploadResult = await _cloudStorageService.UploadFileAsync(encryptedStream, request.FileName!, folderPath);
        if (!uploadResult.Success)
        {
            throw new DomainException(
                userMessage: uploadResult.ErrorMessage,
                logMessage: $"File upload failed: {uploadResult.ErrorMessage}",
                errorCode: ErrorCodes.OperationFailed,
                statusCode: StatusCodes.BadRequest);
        }

        var fileType = _cloudStorageService.DetermineFileType(request.FileName!);

        var bankStatement = new BankStatement
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            TaxFilingCaseId = request.TaxFilingCaseId,
            Month = monthName,
            Year = request.Year,
            BankName = request.BankName.Trim(),
            AccountNumber = request.AccountNumber.Trim(),
            FileUrl = uploadResult.FileUrl,
            FileType = fileType,
            FileName = request.FileName!,
            CloudPublicId = uploadResult.PublicId,
            StorageProvider = _cloudStorageService.ProviderName,
            IsReconciled = false,
            CreatedAt = DateTime.UtcNow,
            UploadedByUserId = userId
        };

        await _bankStatementRepository.CreateAsync(bankStatement);

        entitlement.UsedCount++;
        entitlement.UpdatedAt = DateTime.UtcNow;
        await _featureEntitlementRepository.UpdateAsync(entitlement);

        _logger.LogInfo("Bank statement uploaded: {Id} for {BankName} Account {AccountNumber}, {Month}/{Year}", bankStatement.Id, request.BankName, request.AccountNumber, monthName, request.Year);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.BANK_STATEMENT_UPLOADED,
            userId,
            userContext.Email,
            userContext.Roles,
            userContext.IpAddress,
            null,
            taxFilingCase.Id,
            new { request.TaxFilingCaseId, request.BankName, request.AccountNumber, request.Month, request.Year },
            AuditSeverity.Information);

        return Unit.Value;
    }
}
