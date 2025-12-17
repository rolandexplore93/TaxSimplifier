namespace Domain.Entities;

/// <summary>
/// Tracks the relationship between a referrer and referee
/// Records when milestones are achieved (activation, first subscription)
/// </summary>
public class ReferralTracking : BaseEntity<Guid>
{
    /// <summary>
    /// Reference to the referral code used
    /// </summary>
    public Guid ReferralCodeId { get; set; }

    /// <summary>
    /// User who owns the referral code
    /// </summary>
    public Guid ReferrerId { get; set; }

    /// <summary>
    /// User who used the referral code
    /// </summary>
    public Guid RefereeId { get; set; }

    /// <summary>
    /// Snapshot of the referral code for audit trail
    /// </summary>
    public string ReferralCode { get; set; } = string.Empty;

    // Milestone tracking
    /// <summary>
    /// When the referee activated their account
    /// </summary>
    public DateTime? AccountActivatedAt { get; set; }

    /// <summary>
    /// When the referee made their first subscription
    /// </summary>
    public DateTime? FirstSubscriptionAt { get; set; }

    // Activation bonus tracking
    /// <summary>
    /// Whether activation bonus (100 NGN) has been credited
    /// </summary>
    public bool ActivationBonusCredited { get; set; }

    /// <summary>
    /// Amount of activation bonus credited
    /// </summary>
    public decimal? ActivationBonusAmount { get; set; }

    /// <summary>
    /// When activation bonus was credited
    /// </summary>
    public DateTime? ActivationBonusCreditedAt { get; set; }

    // Aggregate statistics
    /// <summary>
    /// Total bonus earned from this referee across all their subscriptions
    /// </summary>
    public decimal TotalBonusEarned { get; set; }

    /// <summary>
    /// Total number of subscriptions made by this referee
    /// </summary>
    public int TotalSubscriptionCount { get; set; }

    /// <summary>
    /// When this tracking record was created
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When this tracking record was last updated
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public virtual ReferralCode? ReferralCodeEntity { get; set; }
    public virtual User? Referrer { get; set; }
    public virtual User? Referee { get; set; }
    public virtual ICollection<ReferralTransaction> Transactions { get; set; } = new List<ReferralTransaction>();
}
