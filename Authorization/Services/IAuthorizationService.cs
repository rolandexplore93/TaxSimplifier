using Authorization.Models;
using Authorization.Requirements;

namespace Authorization.Services;

public interface IAuthorizationService
{
    /// <summary>
    /// Check if the current user has permission to perform an operation on a resource
    /// </summary>
    Task<AuthorizationResult> AuthorizeAsync(
        AuthorizationContext context,
        AuthorizationMethod method,
        AuthorizationResource resource,
        bool allowOwnerAccess = false);

    /// <summary>
    /// Get all permissions for the current user
    /// </summary>
    Task<List<Permission>> GetUserPermissionsAsync(AuthorizationContext context);
}

/// <summary>
/// Result of an authorization check
/// </summary>
public class AuthorizationResult
{
    public bool Succeeded { get; set; }
    public string? FailureReason { get; set; }
    public List<string> RequiredRoles { get; set; } = new();

    public static AuthorizationResult Success() => new() { Succeeded = true };

    public static AuthorizationResult Fail(string reason, List<string>? requiredRoles = null)
    {
        return new AuthorizationResult
        {
            Succeeded = false,
            FailureReason = reason,
            RequiredRoles = requiredRoles ?? new List<string>()
        };
    }
}
