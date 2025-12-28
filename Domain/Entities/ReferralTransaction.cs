using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Immutable ledger of all referral bonus transactions
/// </summary>
public class ReferralTransaction : BaseEntity<Guid>
{
    /// <summary>
    /// Reference to the tracking record
    /// </summary>
    public Guid ReferralTrackingId { get; set; }

    /// <summary>
    /// User who receives the bonus (the referrer)
    /// </summary>
    public Guid ReferrerId { get; set; }

    /// <summary>
    /// User who triggered the bonus (the referee)
    /// </summary>
    public Guid RefereeId { get; set; }

    /// <summary>
    /// Type of transaction (ActivationBonus, SubscriptionBonus, ManualCredit, Reversal)
    /// </summary>
    public ReferralTransactionType TransactionType { get; set; }

    /// <summary>
    /// Service type that triggered this bonus (NIN, TIN, CAC, TaxReturns, Activation)
    /// </summary>
    public ServiceType? ServiceType { get; set; }

    /// <summary>
    /// Reference to subscription if applicable
    /// </summary>
    public Guid? SubscriptionId { get; set; }

    /// <summary>
    /// Bonus amount in NGN
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Current status of this transaction
    /// </summary>
    public ReferralTransactionStatus Status { get; set; } = ReferralTransactionStatus.Pending;

    /// <summary>
    /// When the transaction was created
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When the bonus was credited to the account
    /// </summary>
    public DateTime? CreditedAt { get; set; }

    /// <summary>
    /// Admin notes or error messages
    /// </summary>
    public string? Notes { get; set; }

    // Navigation properties
    public virtual ReferralTracking? ReferralTracking { get; set; }
    public virtual User? Referrer { get; set; }
    public virtual User? Referee { get; set; }
}
