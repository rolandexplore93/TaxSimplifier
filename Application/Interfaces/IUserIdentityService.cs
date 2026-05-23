using Application.Commands.Auth;
using Application.DTOs.User;

namespace Application.Interfaces;

/// <summary>
/// Service for Identity operations (user creation, authentication, password management)
/// </summary>
public interface IUserIdentityService
{
    // Authentication operations
    Task<UserDto?> AuthenticateUserAsync(string email, string password, string ipAddress);
    Task<Guid> CreateUserAsync(RegisterUserCommand command, Guid? referrerId = null, string? referralCode = null, string? ipAddress = null);
    Task<UserDto> ConfirmUserEmailAsync(string formattedUserId, string token);
    
    // Password operations
    Task SendPasswordResetEmailAsync(string email);
    Task ResetUserPasswordAsync(string email, string token, string newPassword);
    Task ChangeUserPasswordAsync(Guid userId, string currentPassword, string newPassword);
    
    // Email operations
    Task SendEmailConfirmationAsync(string email);
    
    // User queries
    Task<UserDto?> GetUserByIdAsync(Guid userId);
    Task<Dictionary<Guid, UserDto>> GetUsersByIdsAsync(IEnumerable<Guid> userIds);
    //Task<UserDto?> GetUserByEmailAsync(string email);
    Task<IEnumerable<UserDto>> GetAllUsersAsync();
    
    // User management operations
    Task<Guid> CreateUserWithRoleAsync(string email, string password, string firstName, string lastName, string phoneNumber, string role, bool skipEmailConfirmation = false);
    Task UpdateUserAsync(Guid userId, string? firstName = null, string? lastName = null, string? phoneNumber = null, string? email = null, string? tin = null, string? nin = null);
    Task DeactivateUserAsync(Guid userId);
    
    // Role operations
    Task AddUserToRoleAsync(Guid userId, string roleName);
    Task RemoveUserFromRoleAsync(Guid userId, string roleName);
}
