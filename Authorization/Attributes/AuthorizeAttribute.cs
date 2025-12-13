using Authorization.Models;

namespace Authorization.Attributes;

/// <summary>
/// Attribute to mark commands/queries with authorization requirements
/// Applied at Command/Query level for business logic authorization
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public class AuthorizeAttribute : Attribute
{
    public AuthorizationMethod Method { get; }
    public AuthorizationResource Resource { get; }
    public bool AllowOwnerAccess { get; set; } = false;

    public AuthorizeAttribute(AuthorizationMethod method, AuthorizationResource resource)
    {
        Method = method;
        Resource = resource;
    }
}
