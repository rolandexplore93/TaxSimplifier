namespace Authorization.Requirements;

/// <summary>
/// Context information for authorization decisions
/// </summary>
public class AuthorizationContext
{
    public Guid UserId { get; set; }
    public List<string> Roles { get; set; } = new();

    /// <summary>
    /// Resource being accessed (e.g., Tax Profile ID, Document ID)
    /// </summary>
    public string? ResourceId { get; set; }

    /// <summary>
    /// Owner of the resource (if applicable)
    /// </summary>
    public Guid? ResourceOwnerId { get; set; }
}
