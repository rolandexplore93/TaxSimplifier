using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Commands.Roles;

/// <summary>
/// Command to assign a role to a user (Admin operation)
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Users)]
public class AssignUserRoleCommand : IRequest<AssignUserRoleResult>
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    [MaxLength(50)]
    public string RoleName { get; set; } = string.Empty;
}

public class AssignUserRoleResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class AssignUserRoleCommandValidator : AbstractValidator<AssignUserRoleCommand>
{
    private static readonly string[] AllowedRoles = new[]
    {
        "TaxPayer",
        "TaxExpertLead",
        "TaxExpert",
        "Sales",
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

public class AssignUserRoleCommandHandler : IRequestHandler<AssignUserRoleCommand, AssignUserRoleResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public AssignUserRoleCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<AssignUserRoleResult> Handle(AssignUserRoleCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Assigning role {RoleName} to user {UserId}", request.RoleName, request.UserId);

        try
        {
            // Get user
            var user = await _userIdentityService.GetUserByIdAsync(request.UserId);
            if (user == null)
            {
                _loggerManager.LogWarning("User not found: {UserId}", request.UserId);
                return new AssignUserRoleResult
                {
                    Success = false,
                    Message = "User not found",
                    Errors = new[] { "The specified user does not exist" }
                };
            }

            // Check if user already has this role
            if (user.Roles.Contains(request.RoleName))
            {
                _loggerManager.LogInfo("User {UserId} already has role {RoleName}", request.UserId, request.RoleName);
                return new AssignUserRoleResult
                {
                    Success = true,
                    Message = $"User already has the {request.RoleName} role"
                };
            }

            // Assign role
            var assignResult = await _userIdentityService.AddUserToRoleAsync(request.UserId, request.RoleName);

            if (!assignResult.Succeeded)
            {
                _loggerManager.LogWarning("Role assignment failed for user {UserId}: {Errors}",
                    request.UserId,
                    string.Join(", ", assignResult.Errors));

                return new AssignUserRoleResult
                {
                    Success = false,
                    Message = "Role assignment failed",
                    Errors = assignResult.Errors
                };
            }

            _loggerManager.LogInfo("Role {RoleName} assigned to user {UserId} successfully",
                request.RoleName, request.UserId);

            return new AssignUserRoleResult
            {
                Success = true,
                Message = $"Role {request.RoleName} assigned successfully"
            };
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error assigning role {RoleName} to user {UserId}",
                   ex, request.RoleName, request.UserId);
            return new AssignUserRoleResult
            {
                Success = false,
                Message = "An error occurred while assigning the role",
                Errors = new[] { ex.Message }
            };
        }
    }
}
