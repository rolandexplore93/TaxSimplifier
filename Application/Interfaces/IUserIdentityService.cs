using Domain.Enums;

namespace Application.Interfaces;

public interface IUserIdentityService
{
    Task<UserRegistrationResult> RegisterUserAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        string? phoneNumber,
        UserRole role);
    Task<UserLoginResult> LoginAsync(string email, string password, string ipAddress);
    Task<bool> ConfirmEmailAsync(string userId, string token);
    Task<bool> ResendEmailConfirmationAsync(string email);
    Task<bool> ForgotPasswordAsync(string email);
    Task<bool> ResetPasswordAsync(string email, string token, string newPassword);
    Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);
    Task<UserDetailsResult> GetUserByIdAsync(Guid userId);
    Task<UserDetailsResult> GetUserByEmailAsync(string email);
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
    public string Email { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool TwoFactorEnabled { get; set; }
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
    public DateTime CreatedAt { get; set; }
    public IEnumerable<string> Roles { get; set; } = new List<string>();
}
