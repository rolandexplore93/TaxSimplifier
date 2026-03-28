using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using MediatR;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Commands.FMTClasses;

[Authorize(AuthorizationMethod.Delete, AuthorizationResource.FMTClass)]
public class DeleteFMTClassCommand : IRequest<Unit>
{
    public Guid Id { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class DeleteFMTClassCommandHandler : IRequestHandler<DeleteFMTClassCommand, Unit>
{
    private readonly IFMTClassRepository _repository;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;
    private readonly ICurrentUserService _currentUserService;

    public DeleteFMTClassCommandHandler(
        IFMTClassRepository repository,
        IAuditService auditService,
        ILoggerManager logger,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _auditService = auditService;
        _logger = logger;
        _currentUserService = currentUserService;
    }

    public async Task<Unit> Handle(DeleteFMTClassCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "DeleteFMTClass: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var fmtClass = await _repository.GetByIdAsync(request.Id);

        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: "FMT Class not found",
                logMessage: $"DeleteFMTClass failed: Class {request.Id} not found",
                errorCode: ErrorCodes.FmtClassNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        var className = fmtClass.ClassName;
        var planName = fmtClass.PlanName;

        await _repository.DeleteAsync(fmtClass);

        _logger.LogWarning("FMT Class deleted: {ClassName} ({PlanName}) by user {UserId}",
            className, planName, userId);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.FMT_CLASS_DELETED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Warning);

        return Unit.Value;
    }
}
