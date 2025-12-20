using Application.Common.Logging;
using Application.Interfaces;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Auth;

/// <summary>
/// Command to reset password
/// This class now serves as BOTH the DTO and Command (eliminating ResetPasswordRequest duplication)
/// </summary>
public class ResetPasswordCommand : IRequest<ResetPasswordResult>
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; }

    [Required]
    public string Token { get; set; }

    [Required]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long")]
    [MaxLength(100)]
    public string NewPassword { get; set; }

    [Required]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; }
    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class ResetPasswordResult
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255)
            .Matches(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$")
            .WithMessage("Email contains invalid characters");

        RuleFor(x => x.Token)
           .NotEmpty();

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(100)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword).WithMessage("Passwords do not match");
    }
}

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, ResetPasswordResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public ResetPasswordCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<ResetPasswordResult> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Password reset attempt for email: {Email} from IP: {IpAddress}", request.Email, request.IpAddress ?? string.Empty);

        try
        {
            var result = await _userIdentityService.ResetPasswordAsync(
                request.Email,
                request.Token,
                request.NewPassword);

            if (result)
            {
                _loggerManager.LogInfo("Password reset successful for email: {Email}", request.Email);
                return new ResetPasswordResult
                {
                    Success = true,
                    Message = "Password has been reset successfully. You can now login with your new password."
                };
            }

            _loggerManager.LogWarning("Password reset failed for email: {Email}", request.Email);
            return new ResetPasswordResult
            {
                Success = false,
                Message = "Password reset failed",
                Errors = new[] { "Invalid or expired reset token" }
            };
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during password reset for {Email}", ex, request.Email);
            return new ResetPasswordResult
            {
                Success = false,
                Message = "An error occurred during password reset",
                Errors = new[] { "An unexpected error occurred. Please try again later." }
            };
        }
    }
}
