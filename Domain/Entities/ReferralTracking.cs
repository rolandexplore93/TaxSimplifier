using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Tracks referral bonus transactions.
/// Each record represents a single bonus event (activation bonus, subscription bonus, etc.)
/// </summary>
public class ReferralTracking : BaseEntity<Guid>
{
    /// <summary>
    /// User who receives the bonus (the referrer)
    /// </summary>
    public Guid UserId { get; set; }
    public string ReferralCode { get; set; } = string.Empty;
    /// <summary>
    /// User who triggered the bonus by using the referral code (the referee)
    /// </summary>
    public Guid ReferThisUser { get; set; }

    public ReferralBonusType ReferralBonusType { get; set; }

    public ServiceType? ServiceType { get; set; }
    public Guid? SubscriptionId { get; set; }
    public decimal BonusAmountEarned { get; set; }
    public DateTime? BonusCreditedAt { get; set; }
    public ReferralTransactionStatus Status { get; set; } = ReferralTransactionStatus.Pending;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public virtual User? User { get; set; }
    public virtual User? ReferredUser { get; set; }
}
