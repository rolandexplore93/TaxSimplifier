namespace Domain.Entities;

/// <summary>
/// Represents a referral code owned by a user
/// Users receive this code after activating their account
/// </summary>
public class ReferralCode : BaseEntity<Guid>
{
    /// <summary>
    /// User who owns this referral code
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Unique 8-character alphanumeric referral code (e.g., "ADE2X9K4")
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// When the code was created
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When the code expires (null = never expires)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Whether the code is currently active
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Maximum number of times this code can be used (null = unlimited)
    /// </summary>
    public int? UsageLimit { get; set; }

    /// <summary>
    /// Number of times this code has been used
    /// </summary>
    public int TimesUsed { get; set; }

    // Navigation properties
    public virtual User? User { get; set; }
    public virtual ICollection<ReferralTracking> ReferralTrackings { get; set; } = new List<ReferralTracking>();

    /// <summary>
    /// Check if the code is currently valid
    /// </summary>
    public bool IsValid()
    {
        if (!IsActive) return false;
        if (ExpiresAt.HasValue && ExpiresAt.Value < DateTime.UtcNow) return false;
        if (UsageLimit.HasValue && TimesUsed >= UsageLimit.Value) return false;
        return true;
    }

    /// <summary>
    /// Check if the code can be used (not at usage limit)
    /// </summary>
    public bool CanBeUsed()
    {
        return IsValid() && (!UsageLimit.HasValue || TimesUsed < UsageLimit.Value);
    }
}
