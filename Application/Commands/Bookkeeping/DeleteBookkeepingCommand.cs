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

namespace Application.Commands.Bookkeeping;

[Authorize(AuthorizationMethod.Delete, AuthorizationResource.TaxReturns)]
public class DeleteBookkeepingCommand : IRequest<Unit>
{
    public Guid Id { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class DeleteBookkeepingCommandValidator : AbstractValidator<DeleteBookkeepingCommand>
{
    public DeleteBookkeepingCommandValidator()
    {
        RuleFor(x => x.Id)
       .NotEmpty().WithMessage("Bookkeeping ID is required");
    }
}

public class DeleteBookkeepingCommandHandler : IRequestHandler<DeleteBookkeepingCommand, Unit>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly IMediaRepository _mediaRepository;
    private readonly ICloudStorageService _cloudStorageService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public DeleteBookkeepingCommandHandler(
        IBookkeepingRepository bookkeepingRepository,
        IMediaRepository mediaRepository,
        ICloudStorageService cloudStorageService,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _bookkeepingRepository = bookkeepingRepository;
        _mediaRepository = mediaRepository;
        _cloudStorageService = cloudStorageService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<Unit> Handle(DeleteBookkeepingCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "DeleteBookkeeping: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var bookkeeping = await _bookkeepingRepository.GetByIdAsync(request.Id);
        if (bookkeeping == null)
        {
            throw new DomainException(
                userMessage: "Bookkeeping record not found",
                logMessage: $"Bookkeeping {request.Id} not found",
                errorCode: "BOOKKEEPING_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (bookkeeping.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to bookkeeping record",
                logMessage: $"User {userId} attempted to delete Bookkeeping {request.Id}",
                errorCode: "UNAUTHORIZED_ACCESS",
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        var mediaFiles = await _mediaRepository.GetByBookkeepingIdAsync(request.Id);
        foreach (var media in mediaFiles)
        {
            if (!string.IsNullOrEmpty(media.CloudinaryPublicId))
            {
                await _cloudStorageService.DeleteFileAsync(media.CloudinaryPublicId);
            }
        }

        await _bookkeepingRepository.DeleteAsync(bookkeeping);

        _logger.LogInfo("Bookkeeping record deleted: {Id}", request.Id);

        await _auditService.LogAsync(
            bookkeeping.BookkeepingType == BookkeepingType.Inflow ? AuditActionTags.INCOME_BOOKKEEPING_DELETED : AuditActionTags.EXPENSE_BOOKKEEPING_DELETED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            $"Bookkeeping record deleted: {request.Id}",
            AuditSeverity.Warning);

        return Unit.Value;
    }
}
