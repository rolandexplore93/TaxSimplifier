using Application.Common.Logging;
using Application.Common.Validators;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Behaviors;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Commands.Auth;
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
    /// Phone number in E.164 format (e.g., "+2347012345678", "+14155552671")
    /// </summary>
    [Required]
    [MaxLength(16)]
    public string PhoneNumber { get; set; }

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

    /// <summary>
    /// Optional referral code (8 characters)
    /// </summary>
    [StringLength(8, MinimumLength = 8, ErrorMessage = "Invalid referral code")]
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
    /// Business or company name — required when SelectedPackage is PIT_Business/CIT_Company.
    /// </summary>
    [MaxLength(200)]
    public string? BusinessName { get; set; }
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
            .IsValidE164PhoneNumber();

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
            .Length(8).WithMessage("Invalid referral code")
            .When(x => !string.IsNullOrWhiteSpace(x.ReferralCode));

        RuleFor(x => x.ReferralCode)
            .Matches(@"^[a-zA-Z0-9]+$").WithMessage("Invalid referral code format.")
            .When(x => !string.IsNullOrWhiteSpace(x.ReferralCode));

        RuleFor(x => x.SelectedPackage)
            .GreaterThan(0)
            .When(x => x.FromPath != RegistrationPath.Register && x.FromPath != RegistrationPath.Unknown)
            .WithMessage("Selected package is required when registering from a service path");

        RuleFor(x => x.PlanType)
            .IsInEnum()
            .When(x => x.FromPath != RegistrationPath.Register && x.FromPath != RegistrationPath.Unknown && x.PlanType.HasValue)
            .WithMessage("Invalid plan type");

        RuleFor(x => x.TaxYear)
            .GreaterThanOrEqualTo(2023)
            .LessThanOrEqualTo(DateTime.UtcNow.Year)
            .When(x => x.FromPath == RegistrationPath.TaxCategory && x.TaxYear.HasValue)
            .WithMessage("Tax year must be between 2023 and current year");

        RuleFor(x => x.BusinessName)
            .NotEmpty().WithMessage("Business name is required for business/company tax categories")
            .When(x => x.FromPath == RegistrationPath.TaxCategory
                        && x.SelectedPackage.HasValue
                        && x.SelectedPackage.Value >= 2000);

        RuleFor(x => x.BusinessName)
            .MaximumLength(200).WithMessage("Business name cannot exceed 200 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.BusinessName));
    }

    }


public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, RegisterUserResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly IReferralService _referralService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;
    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IFMTClassRepository _fmtClassRepository;

    public RegisterUserCommandHandler(
        IUserIdentityService userIdentityService,
        IReferralService referralService,
        ICurrentUserService currentUserService,
        ILoggerManager loggerManager,
        IAuditService auditService,
        IServiceIntentRepository serviceIntentRepository,
        ISubscriptionService subscriptionService,
        IFMTClassRepository fmtClassRepository)
    {
        _userIdentityService = userIdentityService;
        _referralService = referralService;
        _currentUserService = currentUserService;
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
            request.Role
        };
    }
    public async Task<RegisterUserResult> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        _loggerManager.LogInfo("User {Email}: Starting account creation", request.Email);

        Guid? serviceIntentId = null;
        FMTClass? fmtClass = new();

        if (request.FromPath == RegistrationPath.Unknown) request.FromPath = RegistrationPath.Register;

        // Validate referral code if provided
        Guid? referralCodeId = null;
        Guid? referrerId = null;
        if (!string.IsNullOrWhiteSpace(request.ReferralCode))
        {
            var referralCode = await _referralService.GetValidReferralCodeAsync(request.ReferralCode);
            if (referralCode == null)
            {
                throw new DomainException(
                    userMessage: "Invalid referral code. Provide an empty value if you do not have a valid referral code",
                    logMessage: $"User {request.Email}: Referral code validation failed. Code: '{request.ReferralCode}', Reason: Code not found or expired",
                    errorCode: ErrorCodes.InvalidReferralCode);
            }
            referralCodeId = referralCode.Id;
            referrerId = referralCode.UserId;
        }

        var userId = await _userIdentityService.CreateUserAsync(request, referrerId, request.ReferralCode, userContext?.IpAddress);
        _loggerManager.LogInfo("User {Email}: successful registration initiated from {FromPath} path.", request.Email, request.FromPath.ToString());

        // Update referral code usage count if user was referred
        if (referralCodeId.HasValue && referrerId.HasValue && !string.IsNullOrWhiteSpace(request.ReferralCode))
        {
            // Log this for visibility: referral info has already been stored on user table during account creation (ReferredBy, ReferralCode)
            // Bonus will be credited when user confirms email
            _loggerManager.LogInfo("User {Email} referred by Referrer {ReferrerId} and code {ReferralCode}", request.Email, referrerId.Value, request.ReferralCode);
        }

        if (request.FromPath != RegistrationPath.Register && request.SelectedPackage.HasValue && request.PlanType.HasValue)
        {
            request.BusinessName = request.BusinessName?.Trim();

            try
            {
                if (request.FromPath == RegistrationPath.TaxCategory)
                {
                    if (!Enum.IsDefined(typeof(TaxReturnsPackageKey), request.SelectedPackage!.Value))
                    {
                        throw new DomainException(
                            userMessage: UserMessages.InvalidPricingPlanSelected,
                            logMessage: $"Invalid TaxReturnsPackageKey value: {request.SelectedPackage.Value}",
                            errorCode: ErrorCodes.ResourceNotFound,
                            statusCode: StatusCodes.BadRequest);
                    }

                    fmtClass = await GetFMTClassFromPackageKeyAsync(request.SelectedPackage!.Value, request.Email);
                }

                serviceIntentId = await CreateServiceIntentAsync(userId, request);
                _loggerManager.LogInfo("User {UserId} - email {Email}: ServiceIntent {ServiceIntentId} created.", userId, request.Email, serviceIntentId);

                if (request.FromPath == RegistrationPath.TaxCategory && request.PlanType.Value == PlanType.FreeTrial && request.TaxYear.HasValue && fmtClass != null)
                {
                    try
                    {
                        await _subscriptionService.CreateFreeTrialSubscriptionAsync(userId, fmtClass, request.TaxYear!.Value, request.BusinessName, serviceIntentId);
                        _loggerManager.LogInfo("User {UserId} - email {Email}: free trial subscription activated.", userId, request.Email);
                    }
                    catch (Exception ex)
                    {
                        // Fail gracefully without blocking user registration
                        _loggerManager.LogWarning("User {UserId} - email {Email}: free trial activation failed. {ExceptionMessage}", userId, request.Email, ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerManager.LogError("User {UserId} - email {Email}: Failed to create service intent.", ex, userId, request.Email);
            }
        }

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.USER_REGISTERED,
            userId,
            request.Email,
            new List<string> { request.Role.ToString() },
            userContext?.IpAddress,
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
            BusinessName = request.BusinessName,
            ExpiresAt = null,
            CreatedAt = DateTime.UtcNow
        };
        await _serviceIntentRepository.CreateAsync(serviceIntent);
        return serviceIntent.Id;
    }

    private async Task<FMTClass?> GetFMTClassFromPackageKeyAsync(int packageKey, string email)
    {
        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync((TaxReturnsPackageKey)packageKey);
        if (fmtClass == null)
        {
            // RO 28/03/2026 Fail gracefully. Throwing exception while user registration is already successful with confirmation email sent to them will cause confusion
            // TODO: Register operation should stop at account creation and sending of email confirmation to user.
            // Service intent creation and subscription activation should be a separate flow after email confirmation to avoid confusion and ensure smooth user experience.
            // This will also allow better error handling and support for retrying service intent creation and subscription activation without affecting the core account registration process

            //throw new DomainException(
            //    userMessage: UserMessages.InvalidPricingPlanSelected,
            //    logMessage: $"FMTClass not found for package key {packageKey}",
            //    errorCode: ErrorCodes.ResourceNotFound,
            //    statusCode: StatusCodes.NotFound);

            _loggerManager.LogWarning("User {Email}: free trial activation failed. FMTClass not found for package key {PackageKey}", email, packageKey);
        }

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
