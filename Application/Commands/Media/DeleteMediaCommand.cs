using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Commands.Media;

[Authorize(AuthorizationMethod.Delete, AuthorizationResource.Documents)]
public class DeleteMediaCommand : IRequest<Unit>
{
    public Guid Id { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class DeleteMediaCommandValidator : AbstractValidator<DeleteMediaCommand>
{
    public DeleteMediaCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Media ID is required");
    }
}

public class DeleteMediaCommandHandler : IRequestHandler<DeleteMediaCommand, Unit>
{
    private readonly IMediaRepository _mediaRepository;
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly ICloudStorageService _cloudStorageService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public DeleteMediaCommandHandler(
        IMediaRepository mediaRepository,
        IBookkeepingRepository bookkeepingRepository,
        ICloudStorageService cloudStorageService,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _mediaRepository = mediaRepository;
        _bookkeepingRepository = bookkeepingRepository;
        _cloudStorageService = cloudStorageService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<Unit> Handle(DeleteMediaCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "DeleteMedia: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var media = await _mediaRepository.GetByIdAsync(request.Id);
        if (media == null)
        {
            throw new DomainException(
                userMessage: "Media file not found",
                logMessage: $"Media {request.Id} not found",
                errorCode: "MEDIA_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (media.UploadedByUserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to media file",
                logMessage: $"User {userId} attempted to delete Media {request.Id}",
                errorCode: "UNAUTHORIZED_ACCESS",
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        if (!string.IsNullOrEmpty(media.CloudinaryPublicId))
        {
            var deleteResult = await _cloudStorageService.DeleteFileAsync(media.CloudinaryPublicId);
            if (!deleteResult)
            {
                _logger.LogWarning("Failed to delete file from Cloudinary: {PublicId}", media.CloudinaryPublicId);
            }
        }

        media.IsFileDeleted = true;
        await _mediaRepository.UpdateAsync(media);

        var remainingFiles = await _mediaRepository.GetActiveFilesByBookkeepingIdAsync(media.BookkeepingId);
        if (!remainingFiles.Any())
        {
            var bookkeeping = await _bookkeepingRepository.GetByIdAsync(media.BookkeepingId);
            if (bookkeeping != null)
            {
                bookkeeping.IsFileUploaded = false;
                bookkeeping.ModifiedAt = DateTime.UtcNow;
                await _bookkeepingRepository.UpdateAsync(bookkeeping);
            }
        }

        _logger.LogInfo("Media file deleted: {Id}", request.Id);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.DOCUMENT_DELETED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            new { request.Id, media.OriginalFileName },
            AuditSeverity.Warning);

        return Unit.Value;
    }
}
