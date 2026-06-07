namespace Authorization.Models;

/// <summary>
/// Defines the type of operation being performed on a resource
/// </summary>
public enum AuthorizationMethod
{
    /// <summary>
    /// Read/View operation - GET requests
    /// </summary>
    Read = 1,

    /// <summary>
    /// Create operation - POST requests
    /// </summary>
    Write = 2,

    /// <summary>
    /// Update/Modify operation - PUT/PATCH requests
    /// </summary>
    Update = 3,

    /// <summary>
    /// Delete operation - DELETE requests
    /// </summary>
    Delete = 4,

    /// <summary>
    /// Execute/Process operation - Special operations
    /// </summary>
    Execute = 5,

    /// <summary>
    /// Export data operation
    /// </summary>
    Export = 6,

    /// <summary>
    /// Import data operation
    /// </summary>
    Import = 7,

    /// <summary>
    /// Approve operation - Workflow approvals
    /// </summary>
    Approve = 8,

    /// <summary>
    /// Reject operation - Workflow rejections
    /// </summary>
    Reject = 9,

    /// <summary>
    /// Share operation - Sharing resources with others
    /// </summary>
    Share = 10,

    /// <summary>
    /// Activate a new tax profile by TPN
    /// </summary>
    Activate = 11,
}
