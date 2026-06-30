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
using System.Text.Json.Serialization;

namespace Application.Commands.Media;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.TransactionProof)]
public class UploadMediaCommand : IRequest<UploadMediaResult>
{
    public Guid BookkeepingId { get; set; }
    public Stream FileStream { get; set; }
    public string FileName { get; set; }
    public long FileSizeInBytes { get; set; }
}

public class UploadMediaResult
{
    public Guid Id { get; set; }
    public string FileUrl { get; set; }
    public string FileName { get; set; }
    public FileType FileType { get; set; }
    public long FileSizeInBytes { get; set; }
}

public class UploadMediaCommandValidator : AbstractValidator<UploadMediaCommand>
{
    public UploadMediaCommandValidator()
    {
        RuleFor(x => x.BookkeepingId)
            .NotEmpty().WithMessage("Bookkeeping ID is required");

        RuleFor(x => x.FileStream)
            .NotNull().WithMessage("File is required");

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("File name is required");

        RuleFor(x => x.FileSizeInBytes)
            .GreaterThan(0).WithMessage("File size must be greater than 0");
    }
}

public class UploadMediaCommandHandler : IRequestHandler<UploadMediaCommand, UploadMediaResult>
{
    private readonly IMediaRepository _mediaRepository;
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICloudStorageService _cloudStorageService;
    private readonly IFileEncryptionService _fileEncryptionService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public UploadMediaCommandHandler(
        IMediaRepository mediaRepository,
        IBookkeepingRepository bookkeepingRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICloudStorageService cloudStorageService,
        IFileEncryptionService fileEncryptionService,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _mediaRepository = mediaRepository;
        _bookkeepingRepository = bookkeepingRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _cloudStorageService = cloudStorageService;
        _fileEncryptionService = fileEncryptionService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<UploadMediaResult> Handle(UploadMediaCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "UploadMedia: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var bookkeeping = await _bookkeepingRepository.GetByIdAsync(request.BookkeepingId);
        if (bookkeeping == null)
        {
            throw new DomainException(
                userMessage: UserMessages.BookkeepingRecordNotFound,
                logMessage: $"Bookkeeping {request.BookkeepingId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }
        if (bookkeeping.UserId != userId)
        {
            throw new DomainException(
                userMessage: UserMessages.Forbidden,
                logMessage: $"User {userId} attempted to upload file to Bookkeeping {request.BookkeepingId}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }
        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(bookkeeping.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: UserMessages.TaxFilingCaseNotFound,
                logMessage: $"TaxFilingCase {bookkeeping.TaxFilingCaseId} not found for bookkeeping {request.BookkeepingId}",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        var folderPath = _cloudStorageService.BuildBookkeepingProofPath(userId, taxFilingCase.TaxYear, bookkeeping.TaxFilingCaseId, request.BookkeepingId);
        var encryptedStream = await _fileEncryptionService.EncryptAsync(request.FileStream);
        var uploadResult = await _cloudStorageService.UploadFileAsync(encryptedStream, request.FileName, folderPath);

        if (!uploadResult.Success)
        {
            throw new DomainException(
                userMessage: uploadResult.ErrorMessage,
                logMessage: $"File upload failed: {uploadResult.ErrorMessage}",
                errorCode: ErrorCodes.OperationFailed,
                statusCode: StatusCodes.BadRequest);
        }

        var fileType = _cloudStorageService.DetermineFileType(request.FileName);

        var media = new Domain.Entities.Media
        {
            Id = UUID.CreateVersion7(),
            FileUrl = uploadResult.FileUrl,
            FileType = fileType,
            BookkeepingId = request.BookkeepingId,
            UploadedByUserId = userId,
            OriginalFileName = request.FileName,
            FileSizeInBytes = request.FileSizeInBytes,
            StorageProvider = _cloudStorageService.ProviderName,
            CloudPublicId = uploadResult.PublicId,
            CreatedAt = DateTime.UtcNow
        };

        await _mediaRepository.CreateAsync(media);

        bookkeeping.IsFileUploaded = true;
        bookkeeping.ModifiedAt = DateTime.UtcNow;
        await _bookkeepingRepository.UpdateAsync(bookkeeping);

        _logger.LogInfo("Media file uploaded: {Id} for Bookkeeping {BookkeepingId}", media.Id, request.BookkeepingId);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.DOCUMENT_UPLOADED,
            userId,
            userContext.Email,
            userContext.Roles,
            userContext.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Information);

        return new UploadMediaResult
        {
            Id = media.Id,
            FileUrl = media.FileUrl,
            FileName = request.FileName,
            FileType = fileType,
            FileSizeInBytes = request.FileSizeInBytes
        };
    }
}
