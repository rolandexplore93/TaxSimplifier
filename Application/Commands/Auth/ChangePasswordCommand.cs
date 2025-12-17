using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Auth;

/// <summary>
/// Command to change password for authenticated user
/// This class now serves as BOTH the DTO and Command (eliminating ChangePasswordRequest duplication)
/// </summary>

// User can only change their own password (owner access)
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Users, AllowOwnerAccess = true)]
public class ChangePasswordCommand : IRequest<ChangePasswordResult>
{
    [JsonIgnore] // Set from ClaimsPrincipal in controller
    public Guid UserId { get; set; }

    [Required]
    [JsonIgnore]
    public string CurrentPassword { get; set; }

    [Required]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long")]
    [MaxLength(100)]
    [JsonIgnore]
    public string NewPassword { get; set; }

    [Required]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
    [JsonIgnore]
    public string ConfirmNewPassword { get; set; }
}

public class ChangePasswordResult
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.CurrentPassword)
             .NotEmpty();

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(100)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character")
            .NotEqual(x => x.CurrentPassword).WithMessage("New password must be different from current password");

        RuleFor(x => x.ConfirmNewPassword)
            .Equal(x => x.NewPassword).WithMessage("Passwords do not match");
    }
}

public class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommand, ChangePasswordResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public ChangePasswordCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<ChangePasswordResult> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Password change attempt for user: {UserId}", request.UserId);

        try
        {
            var result = await _userIdentityService.ChangePasswordAsync(
                 request.UserId,
                 request.CurrentPassword,
                 request.NewPassword);

            if (result)
            {
                _loggerManager.LogInfo("Password changed successfully for user: {UserId}", request.UserId);
                return new ChangePasswordResult
                {
                    Success = true,
                    Message = "Password changed successfully"
                };
            }

            _loggerManager.LogWarning("Password change failed for user: {UserId}", request.UserId);
            return new ChangePasswordResult
            {
                Success = false,
                Message = "Password change failed",
                Errors = new[] { "Current password is incorrect" }
            };
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during password change for user {UserId}", ex, request.UserId);
            return new ChangePasswordResult
            {
                Success = false,
                Message = "An error occurred during password change",
                Errors = new[] { "An unexpected error occurred. Please try again later." }
            };
        }
    }
}
