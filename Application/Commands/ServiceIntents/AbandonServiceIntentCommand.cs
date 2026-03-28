using Application.Common.Logging;
using Application.DTOs.User;
using Application.Exceptions;
using Application.Interfaces;
using Application.Queries.Auth;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Commands.ServiceIntents;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.ServiceIntents, AllowOwnerAccess = true)]
public class AbandonServiceIntentCommand : IRequest<UserDto?>
{
    public Guid ServiceIntentId { get; set; }
}

public class AbandonServiceIntentCommandValidator : AbstractValidator<AbandonServiceIntentCommand>
{
    public AbandonServiceIntentCommandValidator()
    {
        RuleFor(x => x.ServiceIntentId)
            .NotEmpty()
            .WithMessage("Service intent ID is required");
    }
}

public class AbandonServiceIntentCommandHandler : IRequestHandler<AbandonServiceIntentCommand, UserDto?>
{
    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMediator _mediator;
    private readonly ILoggerManager _logger;

    public AbandonServiceIntentCommandHandler(
        IServiceIntentRepository serviceIntentRepository,
        ICurrentUserService currentUserService,
        IMediator mediator,
        ILoggerManager logger)
    {
        _serviceIntentRepository = serviceIntentRepository;
        _currentUserService = currentUserService;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<UserDto?> Handle(AbandonServiceIntentCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "AbandonServiceIntent: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var serviceIntent = await _serviceIntentRepository.GetByIdAsync(request.ServiceIntentId);
        if (serviceIntent == null)
        {
            throw new DomainException(
                userMessage: "Service intent not found",
                logMessage: $"ServiceIntent {request.ServiceIntentId} not found",
                errorCode: ErrorCodes.ServiceIntentNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }
        if (serviceIntent.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to service intent",
                logMessage: $"User {userId} attempted to abandon ServiceIntent {request.ServiceIntentId} owned by {serviceIntent.UserId}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }
        if (serviceIntent.Status != ServiceIntentStatus.Pending)
        {
            throw new DomainException(
                userMessage: "Only pending service intents can be abandoned",
                logMessage: $"Cannot abandon ServiceIntent {request.ServiceIntentId} with status {serviceIntent.Status}",
                errorCode: ErrorCodes.InvalidServiceIntentStatus,
                statusCode: StatusCodes.BadRequestExceptionCode);
        }
        serviceIntent.Status = ServiceIntentStatus.Abandoned;
        serviceIntent.ExpiresAt = DateTime.UtcNow;
        await _serviceIntentRepository.UpdateAsync(serviceIntent);

        _logger.LogInfo("Service intent {ServiceIntentId} marked as abandoned", request.ServiceIntentId);

        var userDto = await _mediator.Send(new GetCurrentUserQuery { UserId = userId }, cancellationToken);
        return userDto;
    }
}
