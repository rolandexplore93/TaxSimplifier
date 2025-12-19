using Application.Commands.Auth;

namespace Application.Interfaces;

public interface IUserIdentityService
{
    // Existing Auth methods
    Task<UserRegistrationResult> RegisterUserAsync(RegisterUserCommand command);
    Task<UserLoginResult> LoginAsync(string email, string password, string ipAddress);
    Task<ConfirmEmailResult> ConfirmEmailAsync(string encryptedUserId, string token);
    Task<bool> ResendEmailConfirmationAsync(string email);
    Task<bool> ForgotPasswordAsync(string email);
    Task<bool> ResetPasswordAsync(string email, string token, string newPassword);
    Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);
    Task<UserDetailsResult> GetUserByIdAsync(Guid userId);
    Task<UserDetailsResult> GetUserByEmailAsync(string email);

    // New User Management methods
    Task<UserCreationResult> CreateUserAsync(string email, string password, string firstName, string lastName, string? phoneNumber, string role, bool skipEmailConfirmation = false);
    Task<UserUpdateResult> UpdateUserAsync(Guid userId, string? firstName = null, string? lastName = null, string? phoneNumber = null, string? email = null);
    Task<UserOperationResult> DeactivateUserAsync(Guid userId);
    Task<IEnumerable<UserDetailsResult>> GetAllUsersAsync();

    // Role Management methods
    Task<UserOperationResult> AddUserToRoleAsync(Guid userId, string roleName);
    Task<UserOperationResult> RemoveUserFromRoleAsync(Guid userId, string roleName);
}

public class UserRegistrationResult
{
    public Guid UserId { get; set; }
    public bool Succeeded { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class UserLoginResult
{
    public Guid UserId { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public string? FromPath { get; set; }
    public IEnumerable<string> Roles { get; set; } = new List<string>();
    public bool Succeeded { get; set; }
    public bool RequiresTwoFactor { get; set; }
    public bool IsLockedOut { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class UserDetailsResult
{
    public Guid Id { get; set; }
    public string Email { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string? PhoneNumber { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool PhoneNumberConfirmed { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public IEnumerable<string> Roles { get; set; } = new List<string>();
}

public class UserCreationResult
{
    public bool Succeeded { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class UserUpdateResult
{
    public bool Succeeded { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class UserOperationResult
{
    public bool Succeeded { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}
