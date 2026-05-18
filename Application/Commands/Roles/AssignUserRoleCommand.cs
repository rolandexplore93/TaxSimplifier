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
/// Command to assign a role to a user (Admin operation)
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Users)]
public class AssignUserRoleCommand : IRequest<Unit>
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    [MaxLength(50)]
    public string RoleName { get; set; } = string.Empty;
    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class AssignUserRoleCommandValidator : AbstractValidator<AssignUserRoleCommand>
{
    private static readonly string[] AllowedRoles = new[]
    {
        "TaxPayer",
        "TaxExpertLead",
        "TaxExpert",
        "Sales",
        "CRO",
        "Developer",
        "Support"
    };

    public AssignUserRoleCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");

        RuleFor(x => x.RoleName)
            .NotEmpty()
            .WithMessage("Role name is required")
            .Must(role => AllowedRoles.Contains(role))
            .WithMessage($"Role must be one of: {string.Join(", ", AllowedRoles)}. Admin role cannot be assigned through this endpoint.");
    }
}

public class AssignUserRoleCommandHandler : IRequestHandler<AssignUserRoleCommand, Unit>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public AssignUserRoleCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager,
        IAuditService auditService)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
        _auditService = auditService;
    }

    public async Task<Unit> Handle(AssignUserRoleCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Assigning role {RoleName} to user {UserId}", request.RoleName, request.UserId);

        try
        {
            var user = await _userIdentityService.GetUserByIdAsync(request.UserId);
            if (user == null)
            {
                _loggerManager.LogWarning("User not found: {UserId}", request.UserId);
                throw new Exception("User not found");
            }
            if (user.Roles.Contains(request.RoleName))
            {
                _loggerManager.LogInfo("User {UserId} already has role {RoleName}", request.UserId, request.RoleName);
                throw new Exception($"User already has the {request.RoleName} role");
            }

            await _userIdentityService.AddUserToRoleAsync(request.UserId, request.RoleName);
            _loggerManager.LogInfo("Role {RoleName} assigned successfully to user {UserId}", request.RoleName, request.UserId);

            await _auditService.LogWithPayloadAsync(
                AuditActionTags.ROLE_ASSIGNED,
                userId: request.UserId,
                userEmail: user.Email,
                ipAddress: request.IpAddress,
                requestPayload: new { UserId = request.UserId, RoleName = request.RoleName },
                severity: AuditSeverity.Information);

            return Unit.Value;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Failed to assign role {RoleName} to user {UserId}", ex, request.RoleName, request.UserId);
            throw;
        }
    }
}
