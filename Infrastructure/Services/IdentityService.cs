using Application.Commands.Auth;
using Application.Exceptions;
using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Extensions;
using Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Identity;
using System.Data;
using System.Net;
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

    public IdentityService(
        IMapper mapper,
        UserManager<ApplicationIdentityUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        SignInManager<ApplicationIdentityUser> signInManager,
        IEmailService emailService,
        IUserIdEncryptionService encryptionService)
    {
        _mapper = mapper;
        _userManager = userManager;
        _roleManager = roleManager;
        _signInManager = signInManager;
        _emailService = emailService;
        _encryptionService = encryptionService;
    }

    public async Task<UserRegistrationResult> RegisterUserAsync(RegisterUserCommand request)
    {
        // Check if user exists
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            return new UserRegistrationResult
            {
                Succeeded = false,
                Errors = new[] { "A user with this email address already exists" }
            };
        }

        var user = new ApplicationIdentityUser
        {
            Id = Domain.Common.UUID.CreateVersion7(),
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            PhoneNumber = request.PhoneNumber,
            EmailConfirmed = false,
            CreatedAt = DateTime.UtcNow,
            FromPath = request.FromPath,
            TermsAgreedAt = DateTime.UtcNow, // User agreed to terms during registration
            RegistrationIpAddress = request.IpAddress
        };

        var result = await _userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            return new UserRegistrationResult
            {
                Succeeded = false,
                Errors = result.Errors.Select(e => e.Description)
            };
        }

        // Ensure role exists
        var roleName = request.Role.ToString();
        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            await _roleManager.CreateAsync(new IdentityRole<Guid> { Id = Domain.Common.UUID.CreateVersion7(), Name = roleName });
        }

        // Assign role
        await _userManager.AddToRoleAsync(user, roleName);

        // Generate and send email confirmation token
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encryptedUserId = _encryptionService.Encrypt(user.Id);
        await _emailService.SendEmailConfirmationAsync(user.Email, user.FirstName, encryptedUserId, token);

        return new UserRegistrationResult
        {
            UserId = user.Id,
            Succeeded = true
        };
    }

    public async Task<UserLoginResult> LoginAsync(string email, string password, string ipAddress)
    {
        var user = await _userManager.FindByEmailAsync(email);

        if (user == null)
        {
            return new UserLoginResult
            {
                Succeeded = false,
                Errors = new[] { "Invalid email or password" }
            };
        }

        // Check if email is confirmed
        if (!user.EmailConfirmed)
        {
            return new UserLoginResult
            {
                Succeeded = false,
                Errors = new[] { "Email not confirmed. Please check your email and confirm your account." }
            };
        }

        var result = await _signInManager.PasswordSignInAsync(user, password, false, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            var roles = await _userManager.GetRolesAsync(user);

            return new UserLoginResult
            {
                UserId = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                EmailConfirmed = user.EmailConfirmed,
                TwoFactorEnabled = user.TwoFactorEnabled,
                Roles = roles,
                Succeeded = true
            };
        }

        if (result.RequiresTwoFactor)
        {
            return new UserLoginResult
            {
                Succeeded = false,
                RequiresTwoFactor = true,
                Errors = new[] { "Two-factor authentication required" }
            };
        }

        if (result.IsLockedOut)
        {
            return new UserLoginResult
            {
                Succeeded = false,
                IsLockedOut = true,
                Errors = new[] { "Account locked due to multiple failed login attempts. Please try again later." }
            };
        }

        return new UserLoginResult
        {
            Succeeded = false,
            Errors = new[] { "Invalid email or password" }
        };
    }

    public async Task<ConfirmEmailResult> ConfirmEmailAsync(string encryptedUserId, string token)
    {
        try
        {
            // Decrypt the user ID
            var userId = _encryptionService.Decrypt(encryptedUserId);

            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return new ConfirmEmailResult { Success = false };
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (result.Succeeded)
            {
                // Send welcome email after successful confirmation
                await _emailService.SendWelcomeEmailAsync(user.Email, user.FirstName);

                // Get user roles
                var roles = await _userManager.GetRolesAsync(user);

                // Return user data for frontend
                return new ConfirmEmailResult
                {
                    Success = true,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    FromPath = user.FromPath,
                    Roles = roles
                };
            }

            return new ConfirmEmailResult { Success = false };
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            // Invalid or tampered encrypted userId
            return new ConfirmEmailResult { Success = false };
        }
    }

    public async Task<bool> ResendEmailConfirmationAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null || user.EmailConfirmed) return false;

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encryptedUserId = _encryptionService.Encrypt(user.Id);
        await _emailService.SendEmailConfirmationAsync(user.Email, user.FirstName, encryptedUserId, token);
        return true;
    }

    public async Task<bool> ForgotPasswordAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return false;

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        await _emailService.SendPasswordResetAsync(user.Email, user.FirstName, token);
        return true;
    }

    public async Task<bool> ResetPasswordAsync(string email, string token, string newPassword)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return false;

        var result = await _userManager.ResetPasswordAsync(user, token, newPassword);
        return result.Succeeded;
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) return false;

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        return result.Succeeded;
    }

    public async Task<UserDetailsResult> GetUserByIdAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) return null;

        var roles = await _userManager.GetRolesAsync(user);

        return new UserDetailsResult
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber,
            EmailConfirmed = user.EmailConfirmed,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            TwoFactorEnabled = user.TwoFactorEnabled,
            CreatedAt = user.CreatedAt,
            Roles = roles
        };
    }

    public async Task<UserDetailsResult> GetUserByEmailAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return null;

        var roles = await _userManager.GetRolesAsync(user);

        return new UserDetailsResult
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber,
            EmailConfirmed = user.EmailConfirmed,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            TwoFactorEnabled = user.TwoFactorEnabled,
            CreatedAt = user.CreatedAt,
            Roles = roles
        };
    }

    // Legacy methods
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
