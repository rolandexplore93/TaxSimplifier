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

[Authorize(AuthorizationMethod.Write, AuthorizationResource.Documents)]
public class UploadMediaCommand : IRequest<UploadMediaResult>
{
    public Guid BookkeepingId { get; set; }
    public Stream FileStream { get; set; }
    public string FileName { get; set; }
    public long FileSizeInBytes { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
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
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public UploadMediaCommandHandler(
        IMediaRepository mediaRepository,
        IBookkeepingRepository bookkeepingRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICloudStorageService cloudStorageService,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _mediaRepository = mediaRepository;
        _bookkeepingRepository = bookkeepingRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _cloudStorageService = cloudStorageService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<UploadMediaResult> Handle(UploadMediaCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "UploadMedia: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var bookkeeping = await _bookkeepingRepository.GetByIdAsync(request.BookkeepingId);
        if (bookkeeping == null)
        {
            throw new DomainException(
                userMessage: "Bookkeeping record not found",
                logMessage: $"Bookkeeping {request.BookkeepingId} not found",
                errorCode: "BOOKKEEPING_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (bookkeeping.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to bookkeeping record",
                logMessage: $"User {userId} attempted to upload file to Bookkeeping {request.BookkeepingId}",
                errorCode: "UNAUTHORIZED_ACCESS",
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(bookkeeping.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: "Tax filing case not found",
                logMessage: $"TaxFilingCase {bookkeeping.TaxFilingCaseId} not found for bookkeeping {request.BookkeepingId}",
                errorCode: "TAX_FILING_CASE_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        var folderPath = _cloudStorageService.BuildBookkeepingProofPath(
            userId,
            taxFilingCase.TaxYear,
            bookkeeping.TaxFilingCaseId,
            request.BookkeepingId);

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

        var media = new Domain.Entities.Media
        {
            Id = UUID.CreateVersion7(),
            FileUrl = uploadResult.FileUrl,
            FileType = fileType,
            BookkeepingId = request.BookkeepingId,
            IsFileDeleted = false,
            UploadedByUserId = userId,
            OriginalFileName = request.FileName,
            FileSizeInBytes = request.FileSizeInBytes,
            StorageProvider = "Cloudinary",
            CloudinaryPublicId = uploadResult.PublicId,
            CreatedAt = DateTime.UtcNow
        };

        await _mediaRepository.CreateAsync(media);

        bookkeeping.IsFileUploaded = true;
        bookkeeping.ModifiedAt = DateTime.UtcNow;
        await _bookkeepingRepository.UpdateAsync(bookkeeping);

        _logger.LogInfo("Media file uploaded: {Id} for Bookkeeping {BookkeepingId}", media.Id, request.BookkeepingId);

        await _auditService.LogAsync(
            AuditActionTags.DOCUMENT_UPLOADED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            $"File uploaded: {request.FileName} for Bookkeeping {request.BookkeepingId}",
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
