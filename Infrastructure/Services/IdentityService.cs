using Application.Commands.Auth;
using Application.Exceptions;
using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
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
        // Base64 encode token
        var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
        var encryptedUserId = _encryptionService.Encrypt(user.Id);
        await _emailService.SendEmailConfirmationAsync(user.Email, user.FirstName, encryptedUserId, encodedToken);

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
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                EmailConfirmed = user.EmailConfirmed,
                TwoFactorEnabled = user.TwoFactorEnabled,
                FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null, 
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

            // If email is already confirmed, return success without re-processing
            if (user.EmailConfirmed)
            {
                var roles = await _userManager.GetRolesAsync(user);

                // Return success but don't send welcome email again
                return new ConfirmEmailResult
                {
                    Success = true,
                    UserId = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
                    Roles = roles.ToList().AsReadOnly()
                };
            }

            // Base64 decode token
            var decodedToken = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(token));
            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);

            if (result.Succeeded)
            {
                // Send welcome email ONLY on first confirmation
                await _emailService.SendWelcomeEmailAsync(user.Email, user.FirstName);

                // Get user roles
                var roles = await _userManager.GetRolesAsync(user);

                // Return user data for frontend
                return new ConfirmEmailResult
                {
                    Success = true,
                    UserId = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
                    Roles = roles.ToList().AsReadOnly()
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
        // Base64 encode token
        var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
        var encryptedUserId = _encryptionService.Encrypt(user.Id);
        await _emailService.SendEmailConfirmationAsync(user.Email, user.FirstName, encryptedUserId, encodedToken);
        return true;
    }

    public async Task<bool> ForgotPasswordAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return false;

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        // Base64 encode token
        var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
        await _emailService.SendPasswordResetAsync(user.Email, user.FirstName, encodedToken);
        return true;
    }

    public async Task<bool> ResetPasswordAsync(string email, string token, string newPassword)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return false;

        // Base64 decode token
        var decodedToken = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(token));
        var result = await _userManager.ResetPasswordAsync(user, decodedToken, newPassword);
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
            IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow,
            CreatedAt = user.CreatedAt,
            Roles = roles
        };
    }

    // ========== USER MANAGEMENT METHODS ==========

    public async Task<UserCreationResult> CreateUserAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        string? phoneNumber,
        string role,
        bool skipEmailConfirmation = false)
    {
        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser != null)
        {
            return new UserCreationResult
            {
                Succeeded = false,
                Errors = new[] { "A user with this email address already exists" }
            };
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
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            return new UserCreationResult
            {
                Succeeded = false,
                Errors = result.Errors.Select(e => e.Description)
            };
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
            // Base64 encode token
            var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
            var encryptedUserId = _encryptionService.Encrypt(user.Id);
            await _emailService.SendEmailConfirmationAsync(user.Email, user.FirstName, encryptedUserId, encodedToken);
        }

        return new UserCreationResult { Succeeded = true };
    }

    public async Task<UserUpdateResult> UpdateUserAsync(
        Guid userId,
        string? firstName = null,
        string? lastName = null,
        string? phoneNumber = null,
        string? email = null)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            return new UserUpdateResult
            {
                Succeeded = false,
                Errors = new[] { "User not found" }
            };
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
                return new UserUpdateResult
                {
                    Succeeded = false,
                    Errors = new[] { "This email address is already in use" }
                };
            }

            user.Email = email;
            user.UserName = email;
            user.EmailConfirmed = false;
            hasChanges = true;

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            // Base64 encode token
            var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
            var encryptedUserId = _encryptionService.Encrypt(user.Id);
            await _emailService.SendEmailConfirmationAsync(email, user.FirstName, encryptedUserId, encodedToken);
        }

        if (!hasChanges)
        {
            return new UserUpdateResult { Succeeded = true };
        }

        var result = await _userManager.UpdateAsync(user);

        return new UserUpdateResult
        {
            Succeeded = result.Succeeded,
            Errors = result.Errors.Select(e => e.Description)
        };
    }

    public async Task<UserOperationResult> DeactivateUserAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            return new UserOperationResult
            {
                Succeeded = false,
                Errors = new[] { "User not found" }
            };
        }

        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;

        var result = await _userManager.UpdateAsync(user);

        return new UserOperationResult
        {
            Succeeded = result.Succeeded,
            Errors = result.Errors.Select(e => e.Description)
        };
    }

    public async Task<IEnumerable<UserDetailsResult>> GetAllUsersAsync()
    {
        var users = _userManager.Users.ToList();
        var userDetailsList = new List<UserDetailsResult>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var isActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow;

            userDetailsList.Add(new UserDetailsResult
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = user.PhoneNumber,
                EmailConfirmed = user.EmailConfirmed,
                PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                TwoFactorEnabled = user.TwoFactorEnabled,
                IsActive = isActive,
                CreatedAt = user.CreatedAt,
                Roles = roles
            });
        }

        return userDetailsList;
    }

    public async Task<UserOperationResult> AddUserToRoleAsync(Guid userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            return new UserOperationResult
            {
                Succeeded = false,
                Errors = new[] { "User not found" }
            };
        }

        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            return new UserOperationResult
            {
                Succeeded = false,
                Errors = new[] { $"Role '{roleName}' does not exist" }
            };
        }

        var result = await _userManager.AddToRoleAsync(user, roleName);

        return new UserOperationResult
        {
            Succeeded = result.Succeeded,
            Errors = result.Errors.Select(e => e.Description)
        };
    }

    public async Task<UserOperationResult> RemoveUserFromRoleAsync(Guid userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            return new UserOperationResult
            {
                Succeeded = false,
                Errors = new[] { "User not found" }
            };
        }

        var result = await _userManager.RemoveFromRoleAsync(user, roleName);

        return new UserOperationResult
        {
            Succeeded = result.Succeeded,
            Errors = result.Errors.Select(e => e.Description)
        };
    }

    // ========== LEGACY METHODS ==========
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
