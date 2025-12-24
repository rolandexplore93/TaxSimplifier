using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Roles;

/// <summary>
/// Command to remove a role from a user (Admin operation)
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Users)]
public class RemoveUserRoleCommand : IRequest<Unit>
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    [MaxLength(50)]
    public string RoleName { get; set; } = string.Empty;
    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class RemoveUserRoleCommandValidator : AbstractValidator<RemoveUserRoleCommand>
{
    public RemoveUserRoleCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");

        RuleFor(x => x.RoleName)
            .NotEmpty()
            .WithMessage("Role name is required")
            .NotEqual("Admin")
            .WithMessage("Admin role cannot be removed through this endpoint");
    }
}

public class RemoveUserRoleCommandHandler : IRequestHandler<RemoveUserRoleCommand, Unit>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public RemoveUserRoleCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager,
        IAuditService auditService)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
        _auditService = auditService;
    }

    public async Task<Unit> Handle(RemoveUserRoleCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Removing role {RoleName} from user {UserId}", request.RoleName, request.UserId);

        try
        {
            await _userIdentityService.RemoveUserFromRoleAsync(request.UserId, request.RoleName);

            _loggerManager.LogInfo("Role {RoleName} removed successfully from user {UserId}", request.RoleName, request.UserId);

            await _auditService.LogAsync(
                AuditActionTags.ROLE_REMOVED,
                request.UserId,
                null,
                new List<string> { request.RoleName },
                null,
                null,
                null,
                null,
                AuditSeverity.Information
            );

            return Unit.Value;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Failed to remove role {RoleName} from user {UserId}", ex, request.RoleName, request.UserId);
            throw;
        }
    }
}
