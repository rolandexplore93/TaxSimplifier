using Application.Commands.Auth;
using Application.Common.Logging;
using Application.DTOs.User;
using Application.Exceptions;
using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Extensions;
using Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Identity;
using System.Data;

namespace Infrastructure.Services;

public class IdentityService : IUserIdentityService
{
    private readonly IMapper _mapper;
    private readonly UserManager<ApplicationIdentityUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly SignInManager<ApplicationIdentityUser> _signInManager;
    private readonly IEmailService _emailService;
    private readonly IUserIdEncryptionService _encryptionService;
    private readonly ILoggerManager _loggerManager;

    public IdentityService(
        IMapper mapper,
        UserManager<ApplicationIdentityUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        SignInManager<ApplicationIdentityUser> signInManager,
        IEmailService emailService,
        IUserIdEncryptionService encryptionService,
        ILoggerManager loggerManager)
    {
        _mapper = mapper;
        _userManager = userManager;
        _roleManager = roleManager;
        _signInManager = signInManager;
        _emailService = emailService;
        _encryptionService = encryptionService;
        _loggerManager = loggerManager;
    }

    public async Task<Guid> CreateUserAsync(RegisterUserCommand request, Guid? referrerId = null, string? referralCode = null)
    {
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            throw new DomainException(
                userMessage: "An account with this email already exists",
                logMessage: $"User registration failed. Email: {request.Email} already exists in the system",
                errorCode: ErrorCodes.UserEmailExists,
                statusCode: StatusCodes.ConflictExceptionCode);
        }

        var existingPhoneUser = _userManager.Users
            .FirstOrDefault(u => u.PhoneNumber == request.PhoneNumber && u.CountryCode == request.CountryCode);

        if (existingPhoneUser != null)
        {
            throw new DomainException(
                userMessage: "An account with this phone number already exists",
                logMessage: $"User registration failed. Phone: +{request.CountryCode}{request.PhoneNumber} already exists in the system",
                errorCode: ErrorCodes.UserPhoneExists,
                statusCode: StatusCodes.ConflictExceptionCode);
        }

        var user = new ApplicationIdentityUser
        {
            Id = Domain.Common.UUID.CreateVersion7(),
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            PhoneNumber = request.PhoneNumber,
            CountryCode = request.CountryCode,
            TIN = request.TIN,
            EmailConfirmed = false,
            CreatedAt = DateTime.UtcNow,
            FromPath = request.FromPath,
            TermsAgreedAt = DateTime.UtcNow,
            RegistrationIpAddress = request.IpAddress,
            ReferredBy = referrerId,
            ReferralCode = referralCode
        };

        var result = await _userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Unable to create your account. Please try again or contact support",
                logMessage: $"User creation failed for {request.Email}. Identity errors: {errors}",
                errorCode: ErrorCodes.UserCreationFailed,
                statusCode: StatusCodes.InternalServerErrorExceptionCode);
        }

        var roleName = request.Role.ToString();
        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            await _roleManager.CreateAsync(new IdentityRole<Guid> { Id = Domain.Common.UUID.CreateVersion7(), Name = roleName });
        }

        await _userManager.AddToRoleAsync(user, roleName);

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
        var formattedUserId = _encryptionService.FormatUserId(user.Id);
        await _emailService.SendEmailConfirmationAsync(user.Email, user.FirstName, formattedUserId, encodedToken);

        return user.Id;
    }

    public async Task<UserDto?> AuthenticateUserAsync(string email, string password, string ipAddress)
    {
        var user = await _userManager.FindByEmailAsync(email);

        if (user == null)
        {
            return null;
        }

        if (!user.EmailConfirmed)
        {
            var hoursSinceCreation = DateTime.UtcNow - user.CreatedAt;
            if (hoursSinceCreation < TimeSpan.FromHours(24))
            {
                throw new DomainException(
                    userMessage: "Please verify your email address and activate your account. Check your inbox and spam folder for the verification email sent to you in the last 24 hours.",
                    logMessage: $"Unconfirmed email login attempt: {email}",
                    errorCode: ErrorCodes.AuthEmailNotConfirmed,
                    statusCode: 401);
            }
            else
            {
                throw new DomainException(
                    userMessage: "Your email address has not been verified. Please request a new verification email and activate your account.",
                    logMessage: $"Login denied: Email not confirmed for {email}",
                    errorCode: ErrorCodes.AuthRequiresResendConfirmationEmail,
                    statusCode: 401);
            }
        }
        var result = await _signInManager.PasswordSignInAsync(user, password, false, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            var roles = await _userManager.GetRolesAsync(user);

            return new UserDto
            {
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                PhoneNumber = user.GetFullPhoneNumberWithPlus(),
                EmailConfirmed = user.EmailConfirmed,
                PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                TwoFactorEnabled = user.TwoFactorEnabled,
                FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
                Roles = roles.ToList(),
                CreatedAt = user.CreatedAt,
                IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow,
                TIN = user.TIN,
                NIN = user.NIN
            };
        }
        if (result.RequiresTwoFactor)
        {
            throw new DomainException(
                userMessage: "Two-factor authentication code required",
                logMessage: $"2FA required for login: {email}",
                errorCode: ErrorCodes.Auth2FARequired,
                statusCode: 401);
        }
        if (result.IsLockedOut)
        {
            throw new DomainException(
                userMessage: "Account locked due to multiple failed login attempts. Please try again later",
                logMessage: $"Account locked: {email}",
                errorCode: ErrorCodes.AuthAccountLocked,
                statusCode: 403);
        }

        return null;
    }

    public async Task<UserDto> ConfirmUserEmailAsync(string formattedUserId, string token)
    {
        Guid userId;
        try
        {
            userId = _encryptionService.UnformatUserId(formattedUserId);
        }
        catch (FormatException)
        {
            throw new DomainException(
                userMessage: "Sorry, we couldn’t confirm your email yet. Please login in again to request a new verification email and activate your account.",
                logMessage: $"Email confirmation failed: Invalid user ID format: {formattedUserId}",
                errorCode: ErrorCodes.AuthEmailConfirmationFailed,
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        try
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new DomainException(
                    userMessage: "Email confirmation failed. Invalid confirmation link",
                    logMessage: $"Email confirmation failed: User {userId} not found",
                    errorCode: ErrorCodes.AuthEmailConfirmationFailed,
                    statusCode: StatusCodes.NotFoundExceptionCode);
            }

            if (user.EmailConfirmed)
            {
                var roles = await _userManager.GetRolesAsync(user);

                return new UserDto
                {
                    UserId = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    PhoneNumber = user.GetFullPhoneNumberWithPlus(),
                    EmailConfirmed = user.EmailConfirmed,
                    PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                    TwoFactorEnabled = user.TwoFactorEnabled,
                    FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
                    Roles = roles.ToList(),
                    CreatedAt = user.CreatedAt,
                    IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow,
                    TIN = user.TIN,
                    NIN = user.NIN,
                    ReferredBy = user.ReferredBy,
                    ReferralCode = user.ReferralCode
                };
            }

            var decodedToken = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(token));
            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);

            if (!result.Succeeded)
            {
                throw new DomainException(
                    userMessage: "Email confirmation failed. The link may be invalid or expired",
                    logMessage: $"Email confirmation failed for user {userId}: {string.Join(", ", result.Errors.Select(e => e.Description))}",
                    errorCode: ErrorCodes.AuthEmailConfirmationFailed);
            }

            // Send welcome email ONLY on first confirmation
            await _emailService.SendWelcomeEmailAsync(user.Email, user.FirstName);

            var roles2 = await _userManager.GetRolesAsync(user);

            return new UserDto
            {
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                PhoneNumber = user.GetFullPhoneNumberWithPlus(),
                EmailConfirmed = true,
                PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                TwoFactorEnabled = user.TwoFactorEnabled,
                FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
                Roles = roles2.ToList(),
                CreatedAt = user.CreatedAt,
                IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow,
                TIN = user.TIN,
                NIN = user.NIN,
                ReferredBy = user.ReferredBy,
                ReferralCode = user.ReferralCode
            };
        }
        catch (Exception ex) when (ex is not DomainException)
        {
            throw new DomainException(
                userMessage: "Email confirmation failed. Invalid confirmation link",
                logMessage: $"Email confirmation failed for user {userId}: {ex.Message}",
                errorCode: ErrorCodes.AuthEmailConfirmationFailed);
        }
    }

    public async Task SendEmailConfirmationAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            throw new DomainException(
                userMessage: "Email does not exist. Please go to our registration page and create your account",
                logMessage: $"Email confirmation requested for non-existent email: {email}",
                errorCode: ErrorCodes.UserNotFound,
                statusCode: 404);
        }

        if (user.EmailConfirmed)
        {
            throw new DomainException(
                userMessage: "Your email address has already been verified. Proceed to login and access your account",
                logMessage: $"Email confirmation requested for already confirmed email: {email}",
                errorCode: ErrorCodes.EmailAlreadyConfirmed);
        }

        if (user.LastEmailConfirmationSentAt.HasValue)
        {
            var timeSinceLastSent = DateTime.UtcNow - user.LastEmailConfirmationSentAt.Value;
            var tokenLifespan = TimeSpan.FromHours(24); // Email confirmation token lifespan is 24 hours

            if (timeSinceLastSent < tokenLifespan)
            {
                var timeLeftOnToken = tokenLifespan - timeSinceLastSent;
                var cooldownHours = (int)timeLeftOnToken.Hours;
                var cooldownMinutes = (int)timeLeftOnToken.Minutes;
                var cooldownTotalMinutes = (int)timeLeftOnToken.TotalMinutes;

                if (cooldownTotalMinutes > 0)
                {
                    throw new DomainException(
                        userMessage: $"Verification email was recently sent. Please check your inbox and spam messages or try again in { (cooldownHours > 0 ? $"{cooldownHours} hour{(cooldownHours > 1 ? "s" : "")} {(cooldownMinutes > 0 ? $"and {cooldownMinutes} minute{(cooldownMinutes > 1 ? "s" : "")}" : "")}"
                        : $"{cooldownMinutes} minute{(cooldownMinutes > 1 ? "s" : "")}") }.",
                        logMessage: $"Email confirmation cooldown active for {email}. Last sent: {user.LastEmailConfirmationSentAt}",
                        errorCode: ErrorCodes.EmailConfirmationCooldown,
                        statusCode: StatusCodes.TooManyRequestsExceptionCode);
                }
            }
        }

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
        var formattedUserId = _encryptionService.FormatUserId(user.Id);
        await _emailService.SendEmailConfirmationAsync(user.Email, user.FirstName, formattedUserId, encodedToken);
        user.LastEmailConfirmationSentAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
    }

    public async Task SendPasswordResetEmailAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            return;
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
        await _emailService.SendPasswordResetAsync(user.Email, user.FirstName, encodedToken);
    }

    public async Task ResetUserPasswordAsync(string email, string token, string newPassword)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            throw new DomainException(
                userMessage: "Password reset failed. Invalid or expired reset link",
                logMessage: $"Password reset attempted for non-existent email: {email}",
                errorCode: ErrorCodes.PasswordResetFailed,
                statusCode: 404);
        }

        var decodedToken = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(token));
        var result = await _userManager.ResetPasswordAsync(user, decodedToken, newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Password reset failed. The link may be invalid or expired",
                logMessage: $"Password reset failed for {email}. Identity errors: {errors}",
                errorCode: ErrorCodes.PasswordResetFailed);
        }
    }

    public async Task ChangeUserPasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new DomainException(
                userMessage: "Unable to change password. User account not found",
                logMessage: $"Password change attempted for non-existent user: {userId}",
                errorCode: ErrorCodes.UserNotFound,
                statusCode: 404);
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Password change failed. Please check your current password",
                logMessage: $"Password change failed for user {userId}. Identity errors: {errors}",
                errorCode: ErrorCodes.PasswordChangeFailed);
        }
        await _emailService.SendPasswordResetConfirmationAsync(user.Email, user.FirstName);
    }

    public async Task<UserDto?> GetUserByIdAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);

        return new UserDto
        {
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            PhoneNumber = user.GetFullPhoneNumberWithPlus(),
            EmailConfirmed = user.EmailConfirmed,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            TwoFactorEnabled = user.TwoFactorEnabled,
            FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
            Roles = roles.ToList(),
            CreatedAt = user.CreatedAt,
            IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow,
            TIN = user.TIN,
            NIN = user.NIN,
            ReferredBy = user.ReferredBy,
            ReferralCode = user.ReferralCode
        };
    }

    //public async Task<UserDto?> GetUserByEmailAsync(string email)
    //{
    //    var user = await _userManager.FindByEmailAsync(email);
    //    if (user == null)
    //    {
    //        return null;
    //    }

    //    var roles = await _userManager.GetRolesAsync(user);

    //    return new UserDto
    //    {
    //        UserId = user.Id,
    //        FirstName = user.FirstName,
    //        LastName = user.LastName,
    //        Email = user.Email,
    //        PhoneNumber = user.GetFullPhoneNumberWithPlus(),
    //        EmailConfirmed = user.EmailConfirmed,
    //        PhoneNumberConfirmed = user.PhoneNumberConfirmed,
    //        TwoFactorEnabled = user.TwoFactorEnabled,
    //        FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
    //        Roles = roles.ToList(),
    //        CreatedAt = user.CreatedAt,
    //        IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow,
    //        TIN = user.TIN,
    //        NIN = user.NIN
    //    };
    //}

    public async Task<IEnumerable<UserDto>> GetAllUsersAsync()
    {
        var users = _userManager.Users.ToList();
        var userDtos = new List<UserDto>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var isActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow;

            userDtos.Add(new UserDto
            {
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                PhoneNumber = user.GetFullPhoneNumberWithPlus(),
                EmailConfirmed = user.EmailConfirmed,
                PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                TwoFactorEnabled = user.TwoFactorEnabled,
                FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
                Roles = roles.ToList(),
                CreatedAt = user.CreatedAt,
                IsActive = isActive,
                TIN = user.TIN,
                NIN = user.NIN
            });
        }

        return userDtos;
    }

    public async Task<Guid> CreateUserWithRoleAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        string phoneNumber,
        string countryCode,
        string role,
        bool skipEmailConfirmation = false)
    {
        if (!Enum.GetNames(typeof(UserRole)).Contains(role))
        {
            throw new DomainException(
                userMessage: "Invalid role specified for user",
                logMessage: $"User creation failed. Invalid role: {role}",
                errorCode: ErrorCodes.InvalidUserRole,
                statusCode: 400);
        }

        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser != null)
        {
            throw new DomainException(
                userMessage: "An account with this email already exists",
                logMessage: $"User creation failed. Email: {email} already exists",
                errorCode: ErrorCodes.UserEmailExists,
                statusCode: 409);
        }

        var existingPhoneUser = _userManager.Users
            .FirstOrDefault(u => u.PhoneNumber == phoneNumber && u.CountryCode == countryCode);

        if (existingPhoneUser != null)
        {
            throw new DomainException(
                userMessage: "An account with this phone number already exists",
                logMessage: $"User creation failed. Phone: +{countryCode}{phoneNumber} already exists",
                errorCode: ErrorCodes.UserPhoneExists,
                statusCode: 409);
        }

        var user = new ApplicationIdentityUser
        {
            Id = Domain.Common.UUID.CreateVersion7(),
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            PhoneNumber = phoneNumber,
            CountryCode = countryCode,
            EmailConfirmed = skipEmailConfirmation,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Unable to create user account. Please try again or contact support",
                logMessage: $"User creation failed for {email}. Identity errors: {errors}",
                errorCode: ErrorCodes.UserCreationFailed,
                statusCode: 500);
        }

        if (!await _roleManager.RoleExistsAsync(role))
        {
            await _roleManager.CreateAsync(new IdentityRole<Guid>
            {
                Id = Domain.Common.UUID.CreateVersion7(),
                Name = role
            });
        }

        await _userManager.AddToRoleAsync(user, role);

        if (!skipEmailConfirmation)
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
            var formattedUserId = _encryptionService.FormatUserId(user.Id);
            await _emailService.SendEmailConfirmationAsync(user.Email, user.FirstName, formattedUserId, encodedToken);
        }

        return user.Id;
    }

    public async Task UpdateUserAsync(
        Guid userId,
        string? firstName = null,
        string? lastName = null,
        string? phoneNumber = null,
        string? email = null,
        string? tin = null,
        string? nin = null)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new DomainException(
                userMessage: "Unable to update user. User account not found",
                logMessage: $"User update attempted for non-existent user: {userId}",
                errorCode: ErrorCodes.UserNotFound,
                statusCode: 404);
        }

        var hasChanges = false;

        if (!string.IsNullOrWhiteSpace(firstName) && firstName != user.FirstName)
        {
            user.FirstName = firstName;
            hasChanges = true;
        }

        if (!string.IsNullOrWhiteSpace(lastName) && lastName != user.LastName)
        {
            user.LastName = lastName;
            hasChanges = true;
        }

        if (!string.IsNullOrWhiteSpace(phoneNumber) && phoneNumber != user.PhoneNumber)
        {
            user.PhoneNumber = phoneNumber;
            hasChanges = true;
        }

        if (!string.IsNullOrWhiteSpace(email) && email != user.Email)
        {
            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null && existingUser.Id != userId)
            {
                throw new DomainException(
                    userMessage: "Email address already exist",
                    logMessage: $"User update failed. Email {email} already exists for different user",
                    errorCode: ErrorCodes.UserEmailExists);
            }

            user.Email = email;
            user.UserName = email;
            user.EmailConfirmed = false;
            hasChanges = true;

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
            var formattedUserId = _encryptionService.FormatUserId(user.Id);
            await _emailService.SendEmailConfirmationAsync(email, user.FirstName, formattedUserId, encodedToken);
        }

        if (!string.IsNullOrWhiteSpace(tin) && tin != user.TIN)
        {
            user.TIN = tin;
            hasChanges = true;
        }

        if (!string.IsNullOrWhiteSpace(nin) && nin != user.NIN)
        {
            user.NIN = nin;
            hasChanges = true;
        }

        if (hasChanges)
        {
            user.UpdatedAt = DateTime.UtcNow;
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new DomainException(
                    userMessage: "Request update failed. Please try again",
                    logMessage: $"User update failed for {userId}. Identity errors: {errors}",
                    errorCode: ErrorCodes.UserUpdateFailed,
                    statusCode: 500);
            }
        }
    }

    public async Task DeactivateUserAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new DomainException(
                userMessage: "Unable to deactivate user. User account not found",
                logMessage: $"User deactivation attempted for non-existent user: {userId}",
                errorCode: ErrorCodes.UserNotFound,
                statusCode: 404);
        }

        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Failed to deactivate user account. Please try again",
                logMessage: $"User deactivation failed for {userId}. Identity errors: {errors}",
                errorCode: ErrorCodes.UserDeactivationFailed,
                statusCode: 500);
        }
    }

    public async Task AddUserToRoleAsync(Guid userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new DomainException(
                userMessage: "User account not found",
                logMessage: $"Role assignment attempted for non-existent user: {userId}",
                errorCode: ErrorCodes.UserNotFound,
                statusCode: 404);
        }

        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            throw new DomainException(
                userMessage: $"Role '{roleName}' does not exist",
                logMessage: $"Role assignment failed. Role '{roleName}' not found",
                errorCode: ErrorCodes.RoleNotFound,
                statusCode: 404);
        }

        var result = await _userManager.AddToRoleAsync(user, roleName);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Failed to assign role to user. Please try again",
                logMessage: $"Add user {userId} to role {roleName} failed. Identity errors: {errors}",
                errorCode: ErrorCodes.RoleAssignmentFailed,
                statusCode: 500);
        }
    }

    public async Task RemoveUserFromRoleAsync(Guid userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new DomainException(
                userMessage: "User account not found",
                logMessage: $"Role removal attempted for non-existent user: {userId}",
                errorCode: ErrorCodes.UserNotFound,
                statusCode: 404);
        }

        var result = await _userManager.RemoveFromRoleAsync(user, roleName);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Failed to remove role from user. Please try again",
                logMessage: $"Remove user {userId} from role {roleName} failed. Identity errors: {errors}",
                errorCode: ErrorCodes.RoleRemovalFailed,
                statusCode: 500);
        }
    }

    public async Task<User> CreateUserAsync(User user)
    {
        var identityUser = _mapper.Map<User, ApplicationIdentityUser>(user);

        var result = await _userManager.CreateAsync(identityUser);

        if (result.Succeeded)
            return _mapper.Map<ApplicationIdentityUser, User>(identityUser);

        throw new Exception(result.GetErrorsAsString());
    }

    public async Task<User> FindUserByIdAsync(Guid id)
    {
        var identityUser = await _userManager.FindByIdAsync(id.ToString());

        if (identityUser == null)
            throw new NotFoundException();

        return _mapper.Map<ApplicationIdentityUser, User>(identityUser);
    }
}
