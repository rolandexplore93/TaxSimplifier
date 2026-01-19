using Application.Common.Logging;
using Application.Exceptions;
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

    /// <summary>
    /// Phone number WITHOUT country code or + prefix (e.g., "7012345678")
    /// Frontend should strip country code before sending
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string PhoneNumber { get; set; }

    /// <summary>
    /// Numeric country calling code (e.g., "234" for Nigeria, "1" for USA, "44" for UK)
    /// </summary>
    [Required]
    [MaxLength(5)]
    public string CountryCode { get; set; }

    [Required]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long")]
    [MaxLength(100)]
    public string Password { get; set; }

    [Required]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; }

    [Required]
    public bool AgreeTermsAndConditions { get; set; }


    public RegistrationPath FromPath { get; set; } = RegistrationPath.Register;

    [JsonIgnore]
    public UserRole Role { get; set; } = UserRole.TaxPayer;

    [JsonIgnore]
    public string? IpAddress { get; set; }

    /// <summary>
    /// Optional referral code (8 characters)
    /// </summary>
    [StringLength(8, MinimumLength = 8, ErrorMessage = "Referral code must be 8 characters")]
    public string? ReferralCode { get; set; }

    /// <summary>
    /// Selected package/plan ID (TaxReturnsPackageKey for TaxReturns, other enums for other services)
    /// Required when FromPath is not Register
    /// </summary>
    public int? SelectedPackage { get; set; }

    /// <summary>
    /// Payment plan type (FreeTrial, PayOnce, FourInstallments)
    /// Required when FromPath is not Register
    /// </summary>
    public PlanType? PlanType { get; set; }

    /// <summary>
    /// Tax year for the subscription (e.g., 2026)
    /// Required when FromPath is TaxReturns/TaxCategory
    /// </summary>
    public int? TaxYear { get; set; }

    /// <summary>
    /// Tax Identification Number (required for TaxReturns subscription)
    /// </summary>
    [MaxLength(20)]
    public string? TIN { get; set; }
}

public class RegisterUserResult
{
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
            .NotEmpty()
            .WithMessage("Phone number is required")
            .Matches(@"^\d+$")
            .WithMessage("Phone number must contain only digits (no spaces, dashes, or + prefix)")
            .MinimumLength(7)
            .WithMessage("Phone number must be at least 7 digits")
            .MaximumLength(20)
            .WithMessage("Phone number must not exceed 20 digits");

        RuleFor(x => x.CountryCode)
            .NotEmpty()
            .WithMessage("Country code is required")
            .Matches(@"^\d{1,4}$")
            .WithMessage("Country code must be 1-4 digits (e.g., 234 for Nigeria, 1 for USA, 44 for UK)");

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
            .WithMessage("Invalid registration path");

        RuleFor(x => x.ReferralCode)
            .Length(8)
            .When(x => !string.IsNullOrWhiteSpace(x.ReferralCode))
            .WithMessage("Referral code must be 8 characters")
            .Matches(@"^[a-zA-Z0-9]+$")
            .When(x => !string.IsNullOrWhiteSpace(x.ReferralCode))
            .WithMessage("Referral code can only contain letters and numbers");

        RuleFor(x => x.SelectedPackage)
            .GreaterThan(0)
            .When(x => x.FromPath != RegistrationPath.Register && x.FromPath != RegistrationPath.Unknown)
            .WithMessage("Selected package is required when registering from a service path");

        RuleFor(x => x.PlanType)
            .IsInEnum()
            .When(x => x.FromPath != RegistrationPath.Register && x.FromPath != RegistrationPath.Unknown && x.PlanType.HasValue)
            .WithMessage("Invalid plan type");

        RuleFor(x => x.TaxYear)
            .GreaterThanOrEqualTo(2020)
            .LessThanOrEqualTo(DateTime.UtcNow.Year + 1)
            .When(x => x.FromPath == RegistrationPath.TaxCategory && x.TaxYear.HasValue)
            .WithMessage("Tax year must be between 2020 and next year");

        RuleFor(x => x.TIN)
            .NotEmpty()
            .WithMessage("TIN is required for tax returns subscription")
            .Matches(@"^[0-9]{8,20}$")
            .WithMessage("TIN must be 8-20 digits")
            .When(x => x.FromPath == RegistrationPath.TaxCategory);
    }

    /// <summary>
    /// Validates phone number format
    /// Supports Nigerian local format (07037673423, 08012345678, 09087654321)
    /// Supports Nigerian international format (+2347037673423, 2347037673423)
    /// Supports other international formats (+1234567890, +447911123456)
    /// </summary>
    //private bool BeValidPhoneNumber(string? phoneNumber)
    //{
    //    if (string.IsNullOrWhiteSpace(phoneNumber))
    //        return true;

    //    // Remove spaces and dashes for validation
    //    var cleaned = phoneNumber.Replace(" ", "").Replace("-", "");

    //    // Nigerian local format (0[789]xxxxxxxxx) - 11 digits starting with 07, 08, or 09
    //    if (System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^0[789]\d{9}$"))
    //        return true;

    //    // Nigerian international format without + (234[789]xxxxxxxxx) - 13 digits
    //    if (System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^234[789]\d{9}$"))
    //        return true;

    //    // Nigerian international format with + (+234[789]xxxxxxxxx)
    //    if (System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^\+234[789]\d{9}$"))
    //        return true;

    //    // Other international formats (E.164 standard)
    //    // Starts with + followed by 1-15 digits, first digit 1-9
    //    if (System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^\+[1-9]\d{1,14}$"))
    //        return true;

    //    // International format without + (loose validation for other countries)
    //    // 10-15 digits, first digit 1-9
    //    if (System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^[1-9]\d{9,14}$"))
    //        return true;

    //    return false;
    //}
}


public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, RegisterUserResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly IReferralService _referralService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;
    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IFMTClassRepository _fmtClassRepository;

    public RegisterUserCommandHandler(
        IUserIdentityService userIdentityService,
        IReferralService referralService,
        ILoggerManager loggerManager,
        IAuditService auditService,
        IServiceIntentRepository serviceIntentRepository,
        ISubscriptionService subscriptionService,
        IFMTClassRepository fmtClassRepository)
    {
        _userIdentityService = userIdentityService;
        _referralService = referralService;
        _loggerManager = loggerManager;
        _auditService = auditService;
        _serviceIntentRepository = serviceIntentRepository;
        _subscriptionService = subscriptionService;
        _fmtClassRepository = fmtClassRepository;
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

        if (request.FromPath == RegistrationPath.Unknown)
        {
            request.FromPath = RegistrationPath.Register;
        }

        // Validate referral code if provided
        Guid? referralCodeId = null;
        Guid? referrerId = null;
        if (!string.IsNullOrWhiteSpace(request.ReferralCode))
        {
            var referralCode = await _referralService.ValidateReferralCodeAsync(request.ReferralCode);
            if (referralCode == null || !referralCode.IsValid())
            {
                throw new DomainException(
                    userMessage: "Invalid or expired referral code",
                    logMessage: $"Referral code validation failed. Email: {request.Email}, Code: '{request.ReferralCode}', Reason: Code not found or expired",
                    errorCode: "REFERRAL_CODE_INVALID");
            }

            referralCodeId = referralCode.Id;
            referrerId = referralCode.UserId;
        }

        var userId = await _userIdentityService.CreateUserAsync(request);

        if (referralCodeId.HasValue && referrerId.HasValue)
        {
            try
            {
                await _referralService.TrackReferralAsync(
                    referralCodeId.Value,
                    referrerId.Value,
                    userId,
                    request.ReferralCode);

                _loggerManager.LogInfo("User {Email} registration - Referral tracked: {ReferrerId} referred {RefereeId}",
                    request.Email, referrerId.Value, userId);
            }
            catch (Exception ex)
            {
                _loggerManager.LogError("Failed to track referral for user {UserId}. [ReferralId {ReferralId} - ReferralCode {ReferralCode}]", ex,
                    userId, referrerId.Value, referralCodeId.Value);
                // Don't fail registration if referral tracking fails
            }
        }

        _loggerManager.LogInfo("User {Email} registration from {FromPath} path is successful ",
         request.Email,
       request.FromPath.ToString());

        Guid? serviceIntentId = null;
        if (request.FromPath != RegistrationPath.Register && request.SelectedPackage.HasValue && request.PlanType.HasValue)
        {
            try
            {
                var fmtClass = await GetFMTClassFromPackageKeyAsync(request.SelectedPackage!.Value);
                serviceIntentId = await CreateServiceIntentAsync(userId, request);
                _loggerManager.LogInfo("ServiceIntent created for user {UserId}: {ServiceIntentId}", userId, serviceIntentId);

                if (request.FromPath == RegistrationPath.TaxCategory && request.PlanType.Value == PlanType.FreeTrial &&
                    request.TaxYear.HasValue && !string.IsNullOrWhiteSpace(request.TIN))
                {
                    await ActivateFreeTrialSubscriptionAsync(userId, request, serviceIntentId.Value, fmtClass);
                    _loggerManager.LogInfo("Free trial subscription activated for user {UserId}", userId);
                }
            }
            catch (Exception ex)
            {
                _loggerManager.LogError("Failed to process service intent for user {UserId}", ex, userId);
            }
        }

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.USER_REGISTERED,
            userId,
            request.Email,
            new List<string> { request.Role.ToString() },
            request.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Information
        );

        return new RegisterUserResult();
    }

    private async Task<Guid> CreateServiceIntentAsync(Guid userId, RegisterUserCommand request)
    {
        var serviceType = MapRegistrationPathToServiceType(request.FromPath);
        //var expiresAt = serviceType == ServiceType.TaxReturns && request.TaxYear.HasValue
        //        ? new DateTime(request.TaxYear.Value, 12, 31)
        //        : (DateTime?)null;

        ServiceIntentStatus initialStatus = (request.PlanType.HasValue && request.PlanType.Value == PlanType.FreeTrial) ? ServiceIntentStatus.FreeTrialStarted : ServiceIntentStatus.Pending;

        var serviceIntent = new ServiceIntent
        {
            Id = Domain.Common.UUID.CreateVersion7(),
            UserId = userId,
            ServiceType = serviceType,
            SelectedPackage = request.SelectedPackage!.Value,
            PlanType = request.PlanType!.Value,
            Status = initialStatus,
            ExpiresAt = null,
            CreatedAt = DateTime.UtcNow
        };

        await _serviceIntentRepository.CreateAsync(serviceIntent);
        return serviceIntent.Id;
    }

    private async Task ActivateFreeTrialSubscriptionAsync(Guid userId, RegisterUserCommand request, Guid serviceIntentId, FMTClass fmtClass)
    {
        var taxYear = request.TaxYear!.Value;
        var tin = request.TIN!;

        await _subscriptionService.CreateFreeTrialSubscriptionAsync(
            userId,
            fmtClass,
            taxYear,
            tin,
            serviceIntentId);
    }

    private async Task<FMTClass> GetFMTClassFromPackageKeyAsync(int packageKey)
    {
        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync((TaxReturnsPackageKey)packageKey);
        if (fmtClass == null)
            throw new DomainException(
                userMessage: "Invalid pricing plan selected",
                logMessage: $"FMTClass not found for package key {packageKey}",
                errorCode: "FMT_CLASS_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);

        return fmtClass;
    }

    private ServiceType MapRegistrationPathToServiceType(RegistrationPath fromPath)
    {
        return fromPath switch
        {
            RegistrationPath.TaxCategory => ServiceType.TaxReturns,
            RegistrationPath.NIN => ServiceType.NIN,
            RegistrationPath.TIN => ServiceType.TIN,
            RegistrationPath.CAC => ServiceType.CAC,
            RegistrationPath.Consultation => ServiceType.Consultation,
            _ => ServiceType.TaxReturns
        };
    }
}
