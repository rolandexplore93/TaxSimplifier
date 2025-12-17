namespace Domain.Entities;

/// <summary>
/// User's referral wallet/account
/// Tracks balances, earnings, withdrawals, and statistics
/// </summary>
public class ReferralAccount : BaseEntity<Guid>
{
    /// <summary>
    /// User who owns this account
    /// </summary>
    public Guid UserId { get; set; }

    // Balances
    /// <summary>
    /// Bonus amount that is pending (not yet processed)
    /// </summary>
    public decimal PendingBalance { get; set; }

    /// <summary>
    /// Bonus amount available for withdrawal
    /// </summary>
    public decimal AvailableBalance { get; set; }

    /// <summary>
    /// Total amount earned from referrals (lifetime)
    /// </summary>
    public decimal TotalEarned { get; set; }

    /// <summary>
    /// Total amount withdrawn
    /// </summary>
    public decimal TotalWithdrawn { get; set; }

    // Statistics
    /// <summary>
    /// Total number of users referred
    /// </summary>
    public int TotalReferrals { get; set; }

    /// <summary>
    /// Number of referees who have subscribed to at least one service
    /// </summary>
    public int ActiveReferrals { get; set; }

    // Timestamps
    /// <summary>
    /// When the last bonus was credited
    /// </summary>
    public DateTime? LastCreditedAt { get; set; }

    /// <summary>
    /// When the last withdrawal was made
    /// </summary>
    public DateTime? LastWithdrawalAt { get; set; }

    /// <summary>
    /// When this account was created
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When this account was last updated
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public virtual User? User { get; set; }
}
