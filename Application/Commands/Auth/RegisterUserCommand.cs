using Application.Common.Logging;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Commands.Auth;

/// <summary>
/// Command to register a new user
/// This class now serves as BOTH the DTO and Command (eliminating RegisterRequest duplication)
/// </summary>
public class RegisterUserCommand : IRequest<RegisterUserResult>
{
    [Required]
    [MinLength(2)]
    [MaxLength(100)]
    public string FirstName { get; set; }

    [Required]
    [MinLength(2)]
    [MaxLength(100)]
    public string LastName { get; set; }

    [Required]
    [EmailAddress]
    [MaxLength(100)]
    public string Email { get; set; }

    [Phone]
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [Required]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long")]
    [MaxLength(100)]
    //[JsonIgnore]
    public string Password { get; set; }

    [Required]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match")]
    //[JsonIgnore]
    public string ConfirmPassword { get; set; }

    [Required]
    public bool AgreeTermsAndConditions { get; set; }

    public RegistrationPath? FromPath { get; set; }

    [JsonIgnore]
    public UserRole Role { get; set; } = UserRole.TaxPayer;

    [JsonIgnore]
    public string? IpAddress { get; set; }

    /// <summary>
    /// Optional referral code (8 characters)
    /// </summary>
    [StringLength(8, MinimumLength = 8, ErrorMessage = "Referral code must be 8 characters")]
    public string? ReferralCode { get; set; }
}

public class RegisterUserResult
{
    //public Guid UserId { get; set; }
    //public string Email { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; }
    //public RegistrationPath? FromPath { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(100)
            .Matches(@"^[a-zA-Z\s\-'.]+$")
            .WithMessage("First name can only contain letters, spaces, hyphens, apostrophes, and periods");

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(100)
            .Matches(@"^[a-zA-Z\s\-'.]+$")
            .WithMessage("Last name can only contain letters, spaces, hyphens, apostrophes, and periods");

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255)
            .Matches(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$")
            .WithMessage("Email contains invalid characters");

        RuleFor(x => x.PhoneNumber)
            .MaximumLength(20)
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber))
            // Support both Nigerian local (07037673423) and international (+2347037673423) formats
            // Also supports other international formats for non-Nigerian residence users
            .Must(BeValidPhoneNumber)
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber))
            .WithMessage("Phone number must be a valid Nigerian number (e.g., 07037673423 or +2347037673423) or international format");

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

        RuleFor(x => x.ReferralCode)
            .Length(8)
            .When(x => !string.IsNullOrWhiteSpace(x.ReferralCode))
            .WithMessage("Referral code must be 8 characters")
            .Matches(@"^[a-zA-Z0-9]+$")
            .When(x => !string.IsNullOrWhiteSpace(x.ReferralCode))
            .WithMessage("Referral code can only contain letters and numbers");
    }

    /// <summary>
    /// Validates phone number format
    /// Supports Nigerian local format (07037673423, 08012345678, 09087654321)
    /// Supports Nigerian international format (+2347037673423, 2347037673423)
    /// Supports other international formats (+1234567890, +447911123456)
    /// </summary>
    private bool BeValidPhoneNumber(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            return true;

        // Remove spaces and dashes for validation
        var cleaned = phoneNumber.Replace(" ", "").Replace("-", "");

        // Nigerian local format (0[789]xxxxxxxxx) - 11 digits starting with 07, 08, or 09
        if (System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^0[789]\d{9}$"))
            return true;

        // Nigerian international format without + (234[789]xxxxxxxxx) - 13 digits
        if (System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^234[789]\d{9}$"))
            return true;

        // Nigerian international format with + (+234[789]xxxxxxxxx)
        if (System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^\+234[789]\d{9}$"))
            return true;

        // Other international formats (E.164 standard)
        // Starts with + followed by 1-15 digits, first digit 1-9
        if (System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^\+[1-9]\d{1,14}$"))
            return true;

        // International format without + (loose validation for other countries)
        // 10-15 digits, first digit 1-9
        if (System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^[1-9]\d{9,14}$"))
            return true;

        return false;
    }
}

public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, RegisterUserResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly IReferralService _referralService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public RegisterUserCommandHandler(
        IUserIdentityService userIdentityService,
        IReferralService referralService,
        ILoggerManager loggerManager,
        IAuditService auditService)
    {
        _userIdentityService = userIdentityService;
        _referralService = referralService;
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

        // Validate referral code if provided
        Guid? referralCodeId = null;
        Guid? referrerId = null;
        if (!string.IsNullOrWhiteSpace(request.ReferralCode))
        {
            var referralCode = await _referralService.ValidateReferralCodeAsync(request.ReferralCode);
            if (referralCode == null || !referralCode.IsValid())
            {
                _loggerManager.LogWarning("User {Email} registration: Invalid referral code {Code} provided", request.Email, request.ReferralCode);
                return new RegisterUserResult
                {
                    Success = false,
                    Message = "Invalid or expired referral code. Enter a valid referral code or leave the referral code field as empty.",
                    Errors = new[] { "Invalid or expired referral code. Enter a valid referral code or leave the referral code field as empty." }
                };
            }

            referralCodeId = referralCode.Id;
            referrerId = referralCode.UserId;
        }

        try
        {
            var result = await _userIdentityService.RegisterUserAsync(request);

            if (result.Succeeded)
            {
                // Track referral if code was provided
                if (referralCodeId.HasValue && referrerId.HasValue)
                {
                    try
                    {
                        await _referralService.TrackReferralAsync(
                            referralCodeId.Value,
                            referrerId.Value,
                            result.UserId,
                            request.ReferralCode!);

                        _loggerManager.LogInfo("User {Email} registration - Referral tracked: {ReferrerId} referred {RefereeId}",
                            request.Email, referrerId.Value, result.UserId);
                    }
                    catch (Exception ex)
                    {
                        _loggerManager.LogError("Failed to track referral for user {UserId}. [ReferralId {ReferralId} - ReferralCode {ReferralCode}]", ex,
                            result.UserId, referrerId.Value, referralCodeId.Value);
                        // Don't fail registration if referral tracking fails
                    }
                }

                _loggerManager.LogInfo("User {Email} registration from {FromPath} path is successful ",
                    request.Email,
                    request.FromPath?.ToString() ?? "Unknown");

                await _auditService.LogAsync(
                    AuditActionTags.USER_REGISTERED,
                    result.UserId,
                    request.Email,
                    new List<string> { request.Role.ToString() },
                    request.IpAddress,
                    null, // userAgent
                    null, // taxProfileId
                    JsonSerializer.Serialize(SanitizeRequestForAudit(request)),
                    //JsonSerializer.Serialize(request),
                    AuditSeverity.Information
                );

                return new RegisterUserResult
                {
                    //UserId = result.UserId,
                    //Email = request.Email,
                    Success = true,
                    Message = "Account creation is successful. Please check your email to confirm your account.",
                    //FromPath = request.FromPath
                };
            }

            _loggerManager.LogWarning("User registration failed for {Email}: {Errors}",
                request.Email,
                string.Join(", ", result.Errors));

            return new RegisterUserResult
            {
                Success = false,
                Message = "Account creation failed. Try again later or contact support for help!",
                Errors = result.Errors
            };
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during user {Email} registration", ex, request.Email);
            return new RegisterUserResult
            {
                Success = false,
                Message = "An unexpected error occurred. Please try again later.",
                Errors = new[] { "An error occurred during account creation." }
            };
        }
    }
}
