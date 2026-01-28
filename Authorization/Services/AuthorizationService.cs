using Authorization.Models;
using Authorization.Requirements;
using Domain.Enums;

namespace Authorization.Services;

public class AuthorizationService : IAuthorizationService
{
    public Task<AuthorizationResult> AuthorizeAsync(
        AuthorizationContext context,
        AuthorizationMethod method,
        AuthorizationResource resource,
        bool allowOwnerAccess = false)
    {
        // Parse user roles
        var userRoles = context.Roles
            .Select(r => Enum.TryParse<UserRole>(r, out var role) ? role : (UserRole?)null)
            .Where(r => r.HasValue)
            .Select(r => r!.Value)
            .ToList();

        if (!userRoles.Any())
        {
            return Task.FromResult(AuthorizationResult.Fail(
             "Account has no roles. Contact Support.",
               new List<string> { "Role required" }));
        }

        // Check if user has permission through their role(s)
        bool hasPermission = RolePermissions.HasPermission(userRoles, method, resource);

        if (hasPermission)
        {
            return Task.FromResult(AuthorizationResult.Success());
        }

        // Check for owner access if allowed
        if (allowOwnerAccess)
        {
            // If ResourceOwnerId is not set, assume self-access pattern
            // (user accessing their own data, handler will filter by userId)
            if (!context.ResourceOwnerId.HasValue)
            {
                return Task.FromResult(AuthorizationResult.Success());
            }

            // If ResourceOwnerId is set, verify current user is the owner
            if (context.UserId == context.ResourceOwnerId.Value)
            {
                return Task.FromResult(AuthorizationResult.Success());
            }
        }

        // Get roles that would have this permission
        var rolesWithPermission = GetRolesWithPermission(method, resource);

        return Task.FromResult(AuthorizationResult.Fail(
            $"Permission required for this resource.",
            rolesWithPermission.Select(r => r.ToString()).ToList()));
    }

    public Task<List<Permission>> GetUserPermissionsAsync(AuthorizationContext context)
    {
        var userRoles = context.Roles
            .Select(r => Enum.TryParse<UserRole>(r, out var role) ? role : (UserRole?)null)
            .Where(r => r.HasValue)
            .Select(r => r!.Value)
            .ToList();

        var allPermissions = new HashSet<Permission>();

        foreach (var role in userRoles)
        {
            var rolePermissions = RolePermissions.GetPermissionsForRole(role);
            foreach (var permission in rolePermissions)
            {
                allPermissions.Add(permission);
            }
        }

        return Task.FromResult(allPermissions.ToList());
    }

    private List<UserRole> GetRolesWithPermission(AuthorizationMethod method, AuthorizationResource resource)
    {
        var rolesWithPermission = new List<UserRole>();

        foreach (UserRole role in Enum.GetValues(typeof(UserRole)))
        {
            if (RolePermissions.HasPermission(role, method, resource))
            {
                rolesWithPermission.Add(role);
            }
        }

        return rolesWithPermission;
    }
}
