using Authorization.Models;

namespace Authorization.Requirements;

/// <summary>
/// Represents an authorization requirement for a resource operation
/// </summary>
public class ResourceOperationRequirement
{
    public AuthorizationMethod Method { get; }
    public AuthorizationResource Resource { get; }
    public bool AllowOwnerAccess { get; }

    public ResourceOperationRequirement(
        AuthorizationMethod method,
        AuthorizationResource resource,
        bool allowOwnerAccess = false)
    {
        Method = method;
        Resource = resource;
        AllowOwnerAccess = allowOwnerAccess;
    }
}
