namespace Application.Settings;

/// <summary>
/// Settings for development authentication bypass.
/// Only use in Development environment for faster testing.
/// </summary>
public class DevAuthBypassSettings
{
    /// <summary>
    /// Enable or disable the dev auth bypass. Must be false in Production.
    /// </summary>
    public bool Enabled { get; set; } = false;

    /// <summary>
    /// The user ID to impersonate.
    /// </summary>
    public Guid UserId { get; set; }
}
