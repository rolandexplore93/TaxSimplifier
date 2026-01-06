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

[Authorize(AuthorizationMethod.Write, AuthorizationResource.Documents)]
public class UploadBankStatementCommand : IRequest<UploadBankStatementResult>
{
    [Required]
    public Guid TaxFilingCaseId { get; set; }

    [Required]
    [Range(1, 12)]
    public int Month { get; set; }

    [Required]
    [Range(2020, 2100)]
    public int Year { get; set; }

    [Required]
    [MaxLength(100)]
    public string BankName { get; set; }

    [MaxLength(4)]
    public string? AccountNumberLast4 { get; set; }

    public Stream FileStream { get; set; }
    public string FileName { get; set; }
    public long FileSizeInBytes { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class UploadBankStatementResult
{
    public Guid Id { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }
    public string BankName { get; set; }
    public string FileUrl { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UploadBankStatementCommandValidator : AbstractValidator<UploadBankStatementCommand>
{
    public UploadBankStatementCommandValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty().WithMessage("Tax filing case ID is required");

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12).WithMessage("Month must be between 1 and 12");

        RuleFor(x => x.Year)
            .InclusiveBetween(2020, DateTime.UtcNow.Year).WithMessage("Year must be between 2020 and current year");

        RuleFor(x => x.BankName)
            .NotEmpty().WithMessage("Bank name is required")
            .MaximumLength(100);

        RuleFor(x => x.AccountNumberLast4)
            .MaximumLength(4)
            .Matches(@"^\d{4}$").WithMessage("Account number last 4 must be exactly 4 digits")
            .When(x => !string.IsNullOrEmpty(x.AccountNumberLast4));

        RuleFor(x => x.FileStream)
            .NotNull().WithMessage("File is required");

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("File name is required");

        RuleFor(x => x.FileSizeInBytes)
            .GreaterThan(0).WithMessage("File size must be greater than 0")
            .LessThanOrEqualTo(10485760).WithMessage("File size must not exceed 10MB");
    }
}

public class UploadBankStatementCommandHandler : IRequestHandler<UploadBankStatementCommand, UploadBankStatementResult>
{
    private readonly IBankStatementRepository _bankStatementRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICloudStorageService _cloudStorageService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public UploadBankStatementCommandHandler(
        IBankStatementRepository bankStatementRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICloudStorageService cloudStorageService,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _bankStatementRepository = bankStatementRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _cloudStorageService = cloudStorageService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<UploadBankStatementResult> Handle(UploadBankStatementCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "UploadBankStatement: User ID is null",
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

        // Check if statement already exists for this month/year
        var existing = await _bankStatementRepository.GetByTaxFilingCaseAndMonthYearAsync(
            request.TaxFilingCaseId,
            request.Month,
            request.Year);

        if (existing != null)
        {
            throw new DomainException(
                userMessage: $"Bank statement for {GetMonthName(request.Month)} {request.Year} already exists",
                logMessage: $"Duplicate bank statement upload attempt for {request.Month}/{request.Year}",
                errorCode: "BANK_STATEMENT_ALREADY_EXISTS",
                statusCode: StatusCodes.ConflictExceptionCode);
        }

        var folderPath = _cloudStorageService.BuildBankStatementPath(
            userId,
            taxFilingCase.TaxYear,
            request.TaxFilingCaseId);

        var uploadResult = await _cloudStorageService.UploadFileAsync(
            request.FileStream,
            request.FileName,
            folderPath);

        if (!uploadResult.Success)
        {
            throw new DomainException(
                userMessage: uploadResult.ErrorMessage,
                logMessage: $"File upload failed: {uploadResult.ErrorMessage}",
                errorCode: "FILE_UPLOAD_FAILED",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        var fileType = _cloudStorageService.DetermineFileType(request.FileName);

        var bankStatement = new BankStatement
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            TaxFilingCaseId = request.TaxFilingCaseId,
            Month = request.Month,
            Year = request.Year,
            BankName = request.BankName.Trim(),
            AccountNumberLast4 = request.AccountNumberLast4?.Trim(),
            FileUrl = uploadResult.FileUrl,
            FileType = fileType,
            OriginalFileName = request.FileName,
            FileSizeInBytes = request.FileSizeInBytes,
            CloudinaryPublicId = uploadResult.PublicId,
            StorageProvider = "Cloudinary",
            IsFileDeleted = false,
            IsReconciled = null,
            CreatedAt = DateTime.UtcNow,
            UploadedByUserId = userId
        };

        await _bankStatementRepository.CreateAsync(bankStatement);

        _logger.LogInfo("Bank statement uploaded: {Id} for {Month}/{Year}",
            bankStatement.Id, request.Month, request.Year);

        await _auditService.LogAsync(
            AuditActionTags.BANK_STATEMENT_UPLOADED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            $"Bank statement uploaded: {request.BankName} - {GetMonthName(request.Month)} {request.Year}",
            AuditSeverity.Information);

        return new UploadBankStatementResult
        {
            Id = bankStatement.Id,
            Month = bankStatement.Month,
            Year = bankStatement.Year,
            BankName = bankStatement.BankName,
            FileUrl = bankStatement.FileUrl,
            CreatedAt = bankStatement.CreatedAt
        };
    }

    private string GetMonthName(int month)
    {
        return month switch
        {
            1 => "January",
            2 => "February",
            3 => "March",
            4 => "April",
            5 => "May",
            6 => "June",
            7 => "July",
            8 => "August",
            9 => "September",
            10 => "October",
            11 => "November",
            12 => "December",
            _ => "Unknown"
        };
    }
}
