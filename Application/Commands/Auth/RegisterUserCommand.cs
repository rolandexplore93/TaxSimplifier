using Application.Common.Logging;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Commands.Auth;

public class RegisterUserCommand : IRequest<RegisterUserResult>
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string? PhoneNumber { get; set; }
    [JsonIgnore]
    public string Password { get; set; }
    [JsonIgnore]
    public string ConfirmPassword { get; set; }
    public bool AgreeTermsAndConditions { get; set; }
    public RegistrationPath? FromPath { get; set; }
    public UserRole Role { get; set; }
    public string? IpAddress { get; set; }
}

public class RegisterUserResult
{
    public Guid UserId { get; set; }
    public string Email { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; }
    public RegistrationPath? FromPath { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(100);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255);

        RuleFor(x => x.PhoneNumber)
            .MaximumLength(20)
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(100)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password).WithMessage("Passwords do not match");

        RuleFor(x => x.AgreeTermsAndConditions)
            .Equal(true)
            .WithMessage("You must agree to the terms and conditions to register");

        RuleFor(x => x.FromPath)
            .IsInEnum()
            .When(x => x.FromPath.HasValue)
            .WithMessage("Invalid registration path");
    }
}

public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, RegisterUserResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public RegisterUserCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager,
        IAuditService auditService)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
        _auditService = auditService;
    }

    // Not in use for now for json sanitization: JsonSerializer.Serialize(SanitizeRequestForAudit(request))
    private object SanitizeRequestForAudit(RegisterUserCommand request)
    {
        return new
        {
            request.FirstName,
            request.LastName,
            request.Email,
            request.PhoneNumber,
            Password = "[REDACTED]",
            ConfirmPassword = "[REDACTED]",
            request.AgreeTermsAndConditions,
            request.FromPath,
            request.Role,
            request.IpAddress
        };
    }
    public async Task<RegisterUserResult> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Starting user registration for email: {Email}", request.Email);

        try
        {
            var result = await _userIdentityService.RegisterUserAsync(request);

            if (result.Succeeded)
            {
                _loggerManager.LogInfo("User registered successfully: {Email} with role {Role} from path {FromPath}",
                    request.Email,
                    request.Role.ToString(),
                    request.FromPath?.ToString() ?? "Unknown");

                await _auditService.LogAsync(
                    AuditActionTags.USER_REGISTERED,
                    result.UserId,
                    request.Email,
                    new List<string> { request.Role.ToString() },
                    request.IpAddress,
                    null, // userAgent
                    null, // taxProfileId
                    JsonSerializer.Serialize(request),
                    AuditSeverity.Information
                );

                return new RegisterUserResult
                {
                    UserId = result.UserId,
                    Email = request.Email,
                    Success = true,
                    Message = "User registered successfully. Please check your email to confirm your account.",
                    FromPath = request.FromPath
                };
            }

            _loggerManager.LogWarning("User registration failed for {Email}: {Errors}",
                request.Email,
                string.Join(", ", result.Errors));

            return new RegisterUserResult
            {
                Success = false,
                Message = "User registration failed",
                Errors = result.Errors
            };
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during user registration for {Email}", ex, request.Email);
            return new RegisterUserResult
            {
                Success = false,
                Message = "An error occurred during registration",
                Errors = new[] { "An unexpected error occurred. Please try again later." }
            };
        }
    }
}
