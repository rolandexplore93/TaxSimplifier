namespace Authorization.Requirements;

/// <summary>
/// Context information for authorization decisions
/// </summary>
public class AuthorizationContext
{
    /// <summary>
    /// Current user ID
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Current user's roles
    /// </summary>
    public List<string> Roles { get; set; } = new();

    /// <summary>
    /// Resource being accessed (e.g., Tax Profile ID, Document ID)
    /// </summary>
    public string? ResourceId { get; set; }

    /// <summary>
    /// Owner of the resource (if applicable)
    /// </summary>
    public Guid? ResourceOwnerId { get; set; }

    /// <summary>
    /// IP Address of the request
    /// </summary>
    public string? IpAddress { get; set; }

    /// <summary>
    /// Additional context data
    /// </summary>
    public Dictionary<string, object> AdditionalData { get; set; } = new();
}
