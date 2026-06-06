using Application.Commands.Auth;
using Application.DTOs.User;
using Application.Queries.Users;

namespace Application.Interfaces;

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
    Task SetUserPasswordAsync(Guid userId, string newPassword);
    
    // Email operations
    Task SendEmailConfirmationAsync(string email);
    
    // User queries
    Task<UserDto?> GetUserByIdAsync(Guid userId);
    Task<Dictionary<Guid, UserDto>> GetUsersByIdsAsync(IEnumerable<Guid> userIds);
    //Task<UserDto?> GetUserByEmailAsync(string email);
    Task<IEnumerable<UserDto>> GetAllUsersAsync();
    
    // User management operations
    Task<Guid> CreateUserWithRoleAsync(string email, string password, string firstName, string lastName, string phoneNumber, string role, bool skipEmailConfirmation = false, Guid? createdBy = null);
    Task<Guid> CreateTpcUserAsync(string email, string firstName, string lastName, string phoneNumber, Guid createdBy);
    Task<(IReadOnlyList<TpnClientItem> clients, int totalCount)> GetTpcClientsByTpnAsync(Guid tpnUserId, int page, int pageSize);
    Task SendTpcInvitationAsync(Guid clientId, string practitionerName);
    Task UpdateUserAsync(Guid userId, string? firstName = null, string? lastName = null, string? phoneNumber = null, string? email = null, string? tin = null, string? nin = null);
    Task DeactivateUserAsync(Guid userId);
    
    // Role operations
    Task AddUserToRoleAsync(Guid userId, string roleName);
    Task RemoveUserFromRoleAsync(Guid userId, string roleName);
}
