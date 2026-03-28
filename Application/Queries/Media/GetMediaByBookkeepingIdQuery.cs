using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Queries.Media;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.Documents)]
public class GetMediaByBookkeepingIdQuery : IRequest<GetMediaByBookkeepingIdResult>
{
    public Guid BookkeepingId { get; set; }
}

public class GetMediaByBookkeepingIdResult
{
    public List<MediaDto> Files { get; set; } = new();
}

public class MediaDto
{
    public Guid Id { get; set; }
    public string FileUrl { get; set; }
    public FileType FileType { get; set; }
    public string? OriginalFileName { get; set; }
    public long? FileSizeInBytes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class GetMediaByBookkeepingIdQueryValidator : AbstractValidator<GetMediaByBookkeepingIdQuery>
{
    public GetMediaByBookkeepingIdQueryValidator()
    {
        RuleFor(x => x.BookkeepingId)
            .NotEmpty().WithMessage("Bookkeeping ID is required");
    }
}

public class GetMediaByBookkeepingIdQueryHandler : IRequestHandler<GetMediaByBookkeepingIdQuery, GetMediaByBookkeepingIdResult>
{
    private readonly IMediaRepository _mediaRepository;
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetMediaByBookkeepingIdQueryHandler(
        IMediaRepository mediaRepository,
        IBookkeepingRepository bookkeepingRepository,
        ICurrentUserService currentUserService)
    {
        _mediaRepository = mediaRepository;
        _bookkeepingRepository = bookkeepingRepository;
        _currentUserService = currentUserService;
    }

    public async Task<GetMediaByBookkeepingIdResult> Handle(GetMediaByBookkeepingIdQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "GetMedia: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var bookkeeping = await _bookkeepingRepository.GetByIdAsync(request.BookkeepingId);
        if (bookkeeping == null)
        {
            throw new DomainException(
                userMessage: "Bookkeeping record not found",
                logMessage: $"Bookkeeping {request.BookkeepingId} not found",
                errorCode: ErrorCodes.BookkeepingNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (bookkeeping.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to bookkeeping record",
                logMessage: $"User {userId} attempted to access Bookkeeping {request.BookkeepingId}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        var mediaFiles = await _mediaRepository.GetByBookkeepingIdAsync(request.BookkeepingId);

        var mediaDtos = mediaFiles.Select(m => new MediaDto
        {
            Id = m.Id,
            FileUrl = m.FileUrl,
            FileType = m.FileType,
            OriginalFileName = m.OriginalFileName,
            FileSizeInBytes = m.FileSizeInBytes,
            CreatedAt = m.CreatedAt
        }).ToList();

        return new GetMediaByBookkeepingIdResult
        {
            Files = mediaDtos
        };
    }
}
