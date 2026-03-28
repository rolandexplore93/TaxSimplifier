namespace Domain.Entities;

public class ReferralCode : BaseEntity<Guid>
{
    public Guid UserId { get; set; }

    /// <summary>
    /// Unique 8-character alphanumeric referral code (e.g., "ADE2X9K4")
    /// </summary>
    public string Code { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; }

    /// <summary>
    /// Maximum number of times this code can be used (null = unlimited)
    /// </summary>
    public int? UsageLimit { get; set; }

    /// <summary>
    /// Number of times this code has been used
    /// </summary>
    public int TimesUsed { get; set; }
    public bool IsValid()
    {
        if (!IsActive) return false;
        if (ExpiresAt.HasValue && ExpiresAt.Value < DateTime.UtcNow) return false;
        if (UsageLimit.HasValue && TimesUsed >= UsageLimit.Value) return false;
        return true;
    }

    // Navigation properties
    public virtual User? User { get; set; }
    public virtual ICollection<ReferralTracking> ReferralTrackings { get; set; } = new List<ReferralTracking>();
}
