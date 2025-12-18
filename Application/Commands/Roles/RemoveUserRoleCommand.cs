using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Commands.Roles;

/// <summary>
/// Command to remove a role from a user (Admin operation)
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Users)]
public class RemoveUserRoleCommand : IRequest<RemoveUserRoleResult>
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    [MaxLength(50)]
    public string RoleName { get; set; } = string.Empty;
}

public class RemoveUserRoleResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public IEnumerable<string> Errors { get; set; } = new List<string>();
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

public class RemoveUserRoleCommandHandler : IRequestHandler<RemoveUserRoleCommand, RemoveUserRoleResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public RemoveUserRoleCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<RemoveUserRoleResult> Handle(RemoveUserRoleCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Removing role {RoleName} from user {UserId}", request.RoleName, request.UserId);

        try
        {
            // Get user
            var user = await _userIdentityService.GetUserByIdAsync(request.UserId);
            if (user == null)
            {
                _loggerManager.LogWarning("User not found: {UserId}", request.UserId);
                return new RemoveUserRoleResult
                {
                    Success = false,
                    Message = "User not found",
                    Errors = new[] { "The specified user does not exist" }
                };
            }

            // Check if user has this role
            if (!user.Roles.Contains(request.RoleName))
            {
                _loggerManager.LogInfo("User {UserId} does not have role {RoleName}", request.UserId, request.RoleName);
                return new RemoveUserRoleResult
                {
                    Success = true,
                    Message = $"User does not have the {request.RoleName} role"
                };
            }

            // Prevent removing last role
            if (user.Roles.Count() == 1)
            {
                _loggerManager.LogWarning("Cannot remove last role from user {UserId}", request.UserId);
                return new RemoveUserRoleResult
                {
                    Success = false,
                    Message = "Cannot remove role",
                    Errors = new[] { "Cannot remove the last role from a user. Assign a new role first." }
                };
            }

            // Remove role
            var removeResult = await _userIdentityService.RemoveUserFromRoleAsync(request.UserId, request.RoleName);

            if (!removeResult.Succeeded)
            {
                _loggerManager.LogWarning("Role removal failed for user {UserId}: {Errors}",
                         request.UserId,
               string.Join(", ", removeResult.Errors));

                return new RemoveUserRoleResult
                {
                    Success = false,
                    Message = "Role removal failed",
                    Errors = removeResult.Errors
                };
            }

            _loggerManager.LogInfo("Role {RoleName} removed from user {UserId} successfully",
                request.RoleName, request.UserId);

            return new RemoveUserRoleResult
            {
                Success = true,
                Message = $"Role {request.RoleName} removed successfully"
            };
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error removing role {RoleName} from user {UserId}",
              ex, request.RoleName, request.UserId);
            return new RemoveUserRoleResult
            {
                Success = false,
                Message = "An error occurred while removing the role",
                Errors = new[] { ex.Message }
            };
        }
    }
}
