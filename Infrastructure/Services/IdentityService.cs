using Application.Commands.Auth;
using Application.Common.Models;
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

    public async Task<Guid> CreateUserAsync(RegisterUserCommand request)
    {
        // Check if user exists
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            throw new InvalidOperationException("A user with this email address already exists");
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
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"User creation failed: {errors}");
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
            throw new EmailNotConfirmedException();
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
                PhoneNumber = user.PhoneNumber,
                EmailConfirmed = user.EmailConfirmed,
                PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                TwoFactorEnabled = user.TwoFactorEnabled,
                FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
                Roles = roles.ToList(),
                CreatedAt = user.CreatedAt,
                IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow
            };
        }

        if (result.RequiresTwoFactor)
        {
            throw new TwoFactorRequiredException();
        }

        if (result.IsLockedOut)
        {
            throw new AccountLockedException();
        }

        return null;
    }

    public async Task<UserDto> ConfirmUserEmailAsync(string encryptedUserId, string token)
    {
        try
        {
            var userId = _encryptionService.Decrypt(encryptedUserId);

            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new EmailConfirmationFailedException("User not found");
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
                    IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow
                };
            }

            var decodedToken = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(token));
            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);

            if (!result.Succeeded)
            {
                throw new EmailConfirmationFailedException("Invalid or expired confirmation token");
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
                EmailConfirmed = true,
                PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                TwoFactorEnabled = user.TwoFactorEnabled,
                FromPath = user.FromPath.HasValue ? user.FromPath.Value.ToString() : null,
                Roles = roles2.ToList(),
                CreatedAt = user.CreatedAt,
                IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow
            };
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            throw new EmailConfirmationFailedException("Invalid confirmation link");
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

    public async Task SendEmailConfirmationAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null || user.EmailConfirmed)
        {
            return;
        }

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
        var encryptedUserId = _encryptionService.Encrypt(user.Id);
        await _emailService.SendEmailConfirmationAsync(user.Email, user.FirstName, encryptedUserId, encodedToken);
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
            throw new InvalidOperationException("User not found");
        }

        var decodedToken = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(token));
        var result = await _userManager.ResetPasswordAsync(user, decodedToken, newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Password reset failed: {errors}");
        }
    }

    public async Task ChangeUserPasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Password change failed: {errors}");
        }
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
            IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow
        };
    }

    public async Task<UserDto?> GetUserByEmailAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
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
            IsActive = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow
        };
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
                IsActive = isActive
            });
        }

        return userDtos;
    }

    // ========== USER MANAGEMENT METHODS ==========

    public async Task<Guid> CreateUserWithRoleAsync(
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
            throw new InvalidOperationException("A user with this email address already exists");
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
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"User creation failed: {errors}");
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
            var encryptedUserId = _encryptionService.Encrypt(user.Id);
            await _emailService.SendEmailConfirmationAsync(user.Email, user.FirstName, encryptedUserId, encodedToken);
        }

        return user.Id;
    }

    public async Task UpdateUserAsync(
        Guid userId,
        string? firstName = null,
        string? lastName = null,
        string? phoneNumber = null,
        string? email = null)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new InvalidOperationException("User not found");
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
                throw new InvalidOperationException("This email address is already in use");
            }

            user.Email = email;
            user.UserName = email;
            user.EmailConfirmed = false;
            hasChanges = true;

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
            var encryptedUserId = _encryptionService.Encrypt(user.Id);
            await _emailService.SendEmailConfirmationAsync(email, user.FirstName, encryptedUserId, encodedToken);
        }

        if (hasChanges)
        {
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"User update failed: {errors}");
            }
        }
    }

    public async Task DeactivateUserAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"User deactivation failed: {errors}");
        }
    }

    public async Task AddUserToRoleAsync(Guid userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            throw new InvalidOperationException($"Role '{roleName}' does not exist");
        }

        var result = await _userManager.AddToRoleAsync(user, roleName);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Add user to role failed: {errors}");
        }
    }

    public async Task RemoveUserFromRoleAsync(Guid userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        var result = await _userManager.RemoveFromRoleAsync(user, roleName);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Remove user from role failed: {errors}");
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
