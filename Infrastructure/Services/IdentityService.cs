using Application.Commands.Auth;
using Application.Common.Logging;
using Application.DTOs.User;
using Application.Exceptions;
using Application.Interfaces;
using Application.Queries.Users;
using AutoMapper;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Extensions;
using Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Data;
using static QRCoder.PayloadGenerator;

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
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;

    public IdentityService(
        IMapper mapper,
        UserManager<ApplicationIdentityUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        SignInManager<ApplicationIdentityUser> signInManager,
        IEmailService emailService,
        IUserIdEncryptionService encryptionService,
        ILoggerManager loggerManager,
        ITaxFilingCaseRepository taxFilingCaseRepository)
    {
        _mapper = mapper;
        _userManager = userManager;
        _roleManager = roleManager;
        _signInManager = signInManager;
        _emailService = emailService;
        _encryptionService = encryptionService;
        _loggerManager = loggerManager;
        _taxFilingCaseRepository = taxFilingCaseRepository;
    }

    public async Task<Guid> CreateUserAsync(RegisterUserCommand request, Guid? referrerId = null, string? referralCode = null, string? ipAddress = null)
    {
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            throw new DomainException(
                userMessage: "An account with this email already exists",
                logMessage: $"User {existingUser.Id} - email {request.Email}: registration failed. Email already exists in the system",
                errorCode: ErrorCodes.ResourceAlreadyExists,
                statusCode: StatusCodes.Conflict);
        }

        var existingPhoneUser = _userManager.Users.FirstOrDefault(u => u.PhoneNumber == request.PhoneNumber);
        if (existingPhoneUser != null)
        {
            throw new DomainException(
                userMessage: "An account with this phone number already exists",
                logMessage: $"User {existingPhoneUser.Id} - phone {request.PhoneNumber}: registration failed. Phone number already exists in the system",
                errorCode: ErrorCodes.ResourceAlreadyExists,
                statusCode: StatusCodes.Conflict);
        }

        var user = new ApplicationIdentityUser
        {
            Id = Domain.Common.UUID.CreateVersion7(),
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            PhoneNumber = request.PhoneNumber,
            TIN = null,
            EmailConfirmed = false,
            CreatedAt = DateTime.UtcNow,
            FromPath = request.FromPath,
            TermsAgreedAt = DateTime.UtcNow,
            RegistrationIpAddress = ipAddress,
            ReferredBy = referrerId,
            ReferralCode = referralCode
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "We are unable to create your account at this time. Please try again or contact support.",
                logMessage: $"User {user.Id} - email {request.Email}: User creation failed. Identity errors: {errors}",
                errorCode: ErrorCodes.OperationFailed,
                statusCode: StatusCodes.InternalServerError);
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

        if (user == null) return null;
        if (!user.EmailConfirmed)
        {
            var hoursSinceCreation = DateTime.UtcNow - user.CreatedAt;
            if (hoursSinceCreation < TimeSpan.FromHours(24))
            {
                throw new DomainException(
                    userMessage: "Please verify your email address and activate your account. Check your inbox and spam folder for the verification email sent to you in the last 24 hours.",
                    logMessage: $"User {user.Id} ({email}): login failed - email not confirmed.",
                    errorCode: ErrorCodes.AuthEmailNotConfirmed,
                    statusCode: 401);
            }
            else
            {
                throw new DomainException(
                    userMessage: "Your email address has not been verified. Please request a new verification email and activate your account.",
                    logMessage: $"User {user.Id} ({email}): login failed - email not confirmed.",
                    errorCode: ErrorCodes.AuthRequiresResendConfirmationEmail,
                    statusCode: 401);
            }
        }
        var result = await _signInManager.PasswordSignInAsync(user, password, isPersistent: false, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            user.LastLoginAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            var roles = await _userManager.GetRolesAsync(user);

            return new UserDto
            {
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                EmailConfirmed = user.EmailConfirmed,
                PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                TwoFactorEnabled = user.TwoFactorEnabled,
                FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
                Roles = roles.ToList(),
                CreatedAt = user.CreatedAt,
                IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow,
                MemberSince = user.CreatedAt,
                LastLogin = user.LastLoginAt,
                IsPasswordSet = !string.IsNullOrEmpty(user.PasswordHash)
            };
        }
        if (result.RequiresTwoFactor)
        {
            throw new DomainException(
                userMessage: "Two-factor authentication code required",
                logMessage: $"User {user.Id} ({email}): login failed - 2FA required",
                errorCode: ErrorCodes.Auth2FARequired,
                statusCode: 401);
        }
        if (result.IsLockedOut)
        {
            throw new DomainException(
                userMessage: "Account locked due to multiple failed login attempts. Please try again later",
                logMessage: $"User {user.Id} ({email}): login failed - account locked due to multiple failed login attempts",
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
                statusCode: StatusCodes.BadRequest);
        }

        try
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new DomainException(
                    userMessage: "Email confirmation failed. Invalid confirmation link",
                    logMessage: $"User {userId}: email confirmation failed - user not found",
                    errorCode: ErrorCodes.AuthEmailConfirmationFailed,
                    statusCode: StatusCodes.NotFound);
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
                    PhoneNumber = user.PhoneNumber,
                    EmailConfirmed = user.EmailConfirmed,
                    PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                    TwoFactorEnabled = user.TwoFactorEnabled,
                    FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
                    Roles = roles.ToList(),
                    CreatedAt = user.CreatedAt,
                    IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow,
                    MemberSince = user.CreatedAt,
                    LastLogin = user.LastLoginAt,
                    ReferredBy = user.ReferredBy,
                    ReferralCode = user.ReferralCode,
                    IsPasswordSet = !string.IsNullOrEmpty(user.PasswordHash)
                };
            }

            var decodedToken = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(token));
            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);

            if (!result.Succeeded)
            {
                throw new DomainException(
                    userMessage: "Email confirmation failed. The link may be invalid or expired",
                    logMessage: $"User {userId}: email confirmation failed - {string.Join(", ", result.Errors.Select(e => e.Description))}",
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
                PhoneNumber = user.PhoneNumber,
                EmailConfirmed = user.EmailConfirmed,
                PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                TwoFactorEnabled = user.TwoFactorEnabled,
                FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
                Roles = roles2.ToList(),
                CreatedAt = user.CreatedAt,
                IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow,
                MemberSince = user.CreatedAt,
                LastLogin = user.LastLoginAt,
                ReferredBy = user.ReferredBy,
                ReferralCode = user.ReferralCode,
                IsPasswordSet = !string.IsNullOrEmpty(user.PasswordHash)
            };
        }
        catch (Exception ex) when (ex is not DomainException)
        {
            throw new DomainException(
                userMessage: "Email confirmation failed. Invalid confirmation link",
                logMessage: $"User {userId}: email confirmation failed - {ex.Message}",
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
                logMessage: $"User {email}: email confirmation requested for non-existent email",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: 404);
        }

        if (user.EmailConfirmed)
        {
            throw new DomainException(
                userMessage: "Your email address has already been verified. Proceed to login and access your account",
                logMessage: $"User {user.Id} ({email}): email confirmation requested for already confirmed email",
                errorCode: ErrorCodes.EmailAlreadyConfirmed);
        }

        await EmailCooldownChecks(user, lifeSpanInHours: 24, isTpcUser: false);

        /*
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
                        logMessage: $"User {user.Id} ({email}): email confirmation cooldown active. Last sent: {user.LastEmailConfirmationSentAt}",
                        errorCode: ErrorCodes.EmailConfirmationCooldown,
                        statusCode: StatusCodes.TooManyRequests);
                }
            }
        }
        */

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
        var formattedUserId = _encryptionService.FormatUserId(user.Id);

        bool result = await _emailService.SendEmailConfirmationAsync(user.Email, user.FirstName, formattedUserId, encodedToken);
        if (!result) await HandleFailedEmailSend();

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
                logMessage: $"User {email}: password reset attempted for non-existent email",
                errorCode: ErrorCodes.OperationFailed,
                statusCode: 404);
        }

        var decodedToken = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(token));
        var result = await _userManager.ResetPasswordAsync(user, decodedToken, newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Password reset failed. The link may be invalid or expired",
                logMessage: $"User {email}: password reset failed. Identity errors: {errors}",
                errorCode: ErrorCodes.OperationFailed);
        }
    }

    public async Task SetUserPasswordAsync(Guid userId, string newPassword)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new DomainException(
                userMessage: "Unable to set password. User account not found",
                logMessage: $"User {userId}: set password attempted for non-existent user",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: 404);
        }
        var result = await _userManager.AddPasswordAsync(user, newPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Failed to set password. Please try again or contact support",
                logMessage: $"User {userId}: set password failed. Identity errors: {errors}",
                errorCode: ErrorCodes.OperationFailed,
                statusCode: 500);
        }
    }

    public async Task ChangeUserPasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new DomainException(
                userMessage: "Unable to change password. Try again or contact support",
                logMessage: $"User {userId}: password change attempted for non-existent user",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: 404);
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Password change failed. Please check your current password or try again.",
                logMessage: $"User {userId}: password change failed. Identity errors: {errors}",
                errorCode: ErrorCodes.OperationFailed);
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
            PhoneNumber = user.PhoneNumber,
            EmailConfirmed = user.EmailConfirmed,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            TwoFactorEnabled = user.TwoFactorEnabled,
            FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
            Roles = roles.ToList(),
            CreatedAt = user.CreatedAt,
            IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow,
            MemberSince = user.CreatedAt,
            LastLogin = user.LastLoginAt,
            IsPasswordSet = !string.IsNullOrEmpty(user.PasswordHash)
        };
    }

    public async Task<Dictionary<Guid, UserDto>> GetUsersByIdsAsync(IEnumerable<Guid> userIds)
    {
        var idList = userIds.ToList();
        var users = await _userManager.Users
            .Where(u => idList.Contains(u.Id))
            .Select(u => new UserDto
            {
                UserId = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName
            })
            .ToListAsync();

        return users.ToDictionary(u => u.UserId);
    }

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
                PhoneNumber = user.PhoneNumber,
                EmailConfirmed = user.EmailConfirmed,
                PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                TwoFactorEnabled = user.TwoFactorEnabled,
                FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
                Roles = roles.ToList(),
                CreatedAt = user.CreatedAt,
                IsActive = isActive,
                MemberSince = user.CreatedAt,
                LastLogin = user.LastLoginAt,
                IsPasswordSet = !string.IsNullOrEmpty(user.PasswordHash)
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
        string role,
        bool skipEmailConfirmation = false,
        Guid? createdBy = null)
    {
        if (!Enum.GetNames(typeof(UserRole)).Contains(role))
        {
            throw new DomainException(
                userMessage: "Invalid role specified for user",
                logMessage: $"User creation failed. Invalid role: {role}",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: 400);
        }

        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser != null)
        {
            throw new DomainException(
                userMessage: "An account with this email already exists",
                logMessage: $"User creation failed. Email: {email} already exists",
                errorCode: ErrorCodes.ResourceAlreadyExists,
                statusCode: 409);
        }

        var existingPhoneUser = _userManager.Users.FirstOrDefault(u => u.PhoneNumber == phoneNumber);

        if (existingPhoneUser != null)
        {
            throw new DomainException(
                userMessage: "An account with this phone number already exists",
                logMessage: $"User creation failed. Phone: {phoneNumber} already exists",
                errorCode: ErrorCodes.ResourceAlreadyExists,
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
            EmailConfirmed = skipEmailConfirmation,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = createdBy
        };

        var result = await _userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Unable to create user account. Please try again or contact support",
                logMessage: $"User creation failed for {email}. Identity errors: {errors}",
                errorCode: ErrorCodes.OperationFailed,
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
                errorCode: ErrorCodes.ResourceNotFound,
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
                    errorCode: ErrorCodes.ResourceAlreadyExists);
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
                    errorCode: ErrorCodes.OperationFailed,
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
                errorCode: ErrorCodes.ResourceNotFound,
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
                errorCode: ErrorCodes.OperationFailed,
                statusCode: 500);
        }
    }

    public async Task AddUserToRoleAsync(Guid userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new DomainException(
                userMessage: UserMessages.UserNotFound,
                logMessage: $"Role assignment attempted for non-existent user: {userId}",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: 404);
        }

        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            throw new DomainException(
                userMessage: $"Role '{roleName}' does not exist",
                logMessage: $"Role assignment failed. Role '{roleName}' not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: 404);
        }

        var result = await _userManager.AddToRoleAsync(user, roleName);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Failed to assign role to user. Please try again",
                logMessage: $"Add user {userId} to role {roleName} failed. Identity errors: {errors}",
                errorCode: ErrorCodes.OperationFailed,
                statusCode: 500);
        }
    }

    public async Task RemoveUserFromRoleAsync(Guid userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new DomainException(
                userMessage: UserMessages.UserNotFound,
                logMessage: $"Role removal attempted for non-existent user: {userId}",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: 404);
        }

        var result = await _userManager.RemoveFromRoleAsync(user, roleName);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Failed to remove role from user. Please try again",
                logMessage: $"Remove user {userId} from role {roleName} failed. Identity errors: {errors}",
                errorCode: ErrorCodes.OperationFailed,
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

    public async Task<(IReadOnlyList<TpnClientItem> clients, int totalCount)> GetTpcClientsByTpnAsync(Guid tpnUserId, int page, int pageSize)
    {
        var allClients = await _userManager.Users
            .AsNoTracking()
            .Where(u => u.CreatedBy == tpnUserId)
            .OrderBy(u => u.CreatedAt)
            .ToListAsync();

        var totalCount = allClients.Count;
        var paged = allClients.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var result = new List<TpnClientItem>(paged.Count);

        foreach (var user in paged)
        {
            var taxCases = await _taxFilingCaseRepository.GetByUserIdAsync(user.Id);
            result.Add(new TpnClientItem
            {
                UserId = user.Id,
                TaxPayer = $"{user.FirstName} {user.LastName}",
                Email = user.Email!,
                Phone = user.PhoneNumber,
                TaxProfilesCount = taxCases.Count(),
                Status = user.EmailConfirmed && !string.IsNullOrEmpty(user.PasswordHash)
            });
        }

        return (result, totalCount);
    }

    /// <summary>
    /// Creates a TaxPractitionerClient account without a password.
    /// The account remains inactive until the client accepts an invitation via <see cref="SendTpcInvitationAsync"/>.
    /// </summary>
    public async Task<Guid> CreateTpcUserAsync(string email, string firstName, string lastName, string phoneNumber, Guid createdBy)
    {
        var existingEmail = await _userManager.FindByEmailAsync(email);
        if (existingEmail != null)
            throw new DomainException(
                userMessage: "An account with this email already exists.",
                logMessage: $"TPC creation failed: email {email} already exists (userId={existingEmail.Id})",
                errorCode: ErrorCodes.ResourceAlreadyExists,
                statusCode: StatusCodes.Conflict);

        var existingPhone = await _userManager.Users.AsNoTracking().FirstOrDefaultAsync(u => u.PhoneNumber == phoneNumber);
        if (existingPhone != null)
            throw new DomainException(
                userMessage: "An account with this phone number already exists.",
                logMessage: $"TPC creation failed: phone {phoneNumber} already exists (userId={existingPhone.Id})",
                errorCode: ErrorCodes.ResourceAlreadyExists,
                statusCode: StatusCodes.Conflict);

        var user = new ApplicationIdentityUser
        {
            Id = Domain.Common.UUID.CreateVersion7(),
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            PhoneNumber = phoneNumber,
            EmailConfirmed = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = createdBy
        };

        // No password at this stage — the account is activated via the invitation/set-password flow.
        var result = await _userManager.CreateAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Unable to create client account. Please try again or contact support.",
                logMessage: $"TPC user creation failed for {email}: {errors}",
                errorCode: ErrorCodes.OperationFailed,
                statusCode: StatusCodes.InternalServerError);
        }

        var roleName = UserRole.TaxPractitionerClient.ToString();
        if (!await _roleManager.RoleExistsAsync(roleName))
            await _roleManager.CreateAsync(new IdentityRole<Guid> { Id = Domain.Common.UUID.CreateVersion7(), Name = roleName });

        await _userManager.AddToRoleAsync(user, roleName);

        _loggerManager.LogInfo("TPC account created for {Email} (userId={UserId}) by TPN {CreatedBy}", email, user.Id, createdBy);
        return user.Id;
    }

    public async Task SendTpcInvitationAsync(Guid clientId, string practitionerName)
    {
        var user = await _userManager.FindByIdAsync(clientId.ToString())
            ?? throw new DomainException(
                userMessage: "Client account not found.",
                logMessage: $"SendTpcInvitation failed: user {clientId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);

        if (user.EmailConfirmed)
            throw new DomainException(
                userMessage: "This client has already accepted their invitation.",
                logMessage: $"SendTpcInvitation skipped: user {clientId} email already confirmed",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: StatusCodes.Conflict);

        await EmailCooldownChecks(user, lifeSpanInHours: 12, isTpcUser: true);

        // override email for test
        //user.Email = "tpc2-fmt@yopmail.com";

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
        var formattedClientId = _encryptionService.FormatUserId(user.Id);

        bool result = await _emailService.SendTPCInviteEmailAsync(user.Email, user.FirstName, practitionerName, formattedClientId, encodedToken);
        if (!result) await HandleFailedEmailSend();

        user.LastEmailConfirmationSentAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
    }

    private async Task HandleFailedEmailSend()
    {
        throw new DomainException(
            userMessage: $"Error occurred sending email. Please try again or contact support.",
            logMessage: $"Failed to send email...",
            errorCode: ErrorCodes.OperationFailed,
            statusCode: StatusCodes.InternalServerError);
    }

    private async Task EmailCooldownChecks(ApplicationIdentityUser user, int? lifeSpanInHours, bool isTpcUser)
    {
        string? userMessage = null;
        if (user.LastEmailConfirmationSentAt.HasValue)
        {
            var timeSinceLastSent = DateTime.UtcNow - user.LastEmailConfirmationSentAt.Value;
            var tokenLifespan = TimeSpan.FromHours(lifeSpanInHours ?? 24); // Email confirmation token lifespan is 24 hours

            if (timeSinceLastSent < tokenLifespan)
            {
                var timeLeftOnToken = tokenLifespan - timeSinceLastSent;
                var cooldownHours = (int)timeLeftOnToken.Hours;
                var cooldownMinutes = (int)timeLeftOnToken.Minutes;
                var cooldownTotalMinutes = (int)timeLeftOnToken.TotalMinutes;

                if (isTpcUser)
                {
                    userMessage = $"Activation email was recently sent to this client inbox or spam folder. Please resend a new one in {(cooldownHours > 0 ? $"{cooldownHours} hour{(cooldownHours > 1 ? "s" : "")} {(cooldownMinutes > 0 ? $"and {cooldownMinutes} minute{(cooldownMinutes > 1 ? "s" : "")}" : "")}"
                        : $"{cooldownMinutes} minute{(cooldownMinutes > 1 ? "s" : "")}")}.";
                }

                if (cooldownTotalMinutes > 0)
                {
                    throw new DomainException(
                        userMessage: userMessage ?? $"Verification email was recently sent. Please check your inbox and spam messages or try again in {(cooldownHours > 0 ? $"{cooldownHours} hour{(cooldownHours > 1 ? "s" : "")} {(cooldownMinutes > 0 ? $"and {cooldownMinutes} minute{(cooldownMinutes > 1 ? "s" : "")}" : "")}"
                        : $"{cooldownMinutes} minute{(cooldownMinutes > 1 ? "s" : "")}")}.",
                        logMessage: $"User {user.Id} ({user.Email}): email confirmation cooldown active. Last sent: {user.LastEmailConfirmationSentAt}",
                        errorCode: ErrorCodes.EmailConfirmationCooldown,
                        statusCode: StatusCodes.TooManyRequests);
                }
            }
        }
    }

}
