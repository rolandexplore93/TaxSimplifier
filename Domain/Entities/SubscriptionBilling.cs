using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Billing record for a subscription (tracks payment schedule and status)
/// </summary>
public class SubscriptionBilling : BaseEntity<Guid>
{
    public Guid Id { get; set; }

    /// <summary>
    /// Subscription this billing record belongs to
    /// </summary>
    public Guid SubscriptionId { get; set; }

    /// <summary>
    /// Billing plan (Annual or Installment)
    /// </summary>
    public BillingPlan BillingPlan { get; set; }

    /// <summary>
    /// Total price of the subscription
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Total amount paid so far
    /// </summary>
    public decimal AmountPaid { get; set; }

    /// <summary>
    /// Balance remaining to be paid
    /// </summary>
    public decimal BalanceRemaining { get; set; }

    /// <summary>
    /// When the next payment is due (null if fully paid)
    /// </summary>
    public DateTime? NextPaymentDueAt { get; set; }

    /// <summary>
    /// When the last payment was made (null if no payment yet)
    /// </summary>
    public DateTime? LastPaymentAt { get; set; }

    /// <summary>
    /// Current billing status
    /// </summary>
    public BillingStatus BillingStatus { get; set; } = BillingStatus.OnTrack;

    /// <summary>
    /// Total amount refunded (default 0)
    /// </summary>
    public decimal RefundedAmount { get; set; }

    /// <summary>
    /// When the billing record was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the billing record was last updated
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// When free trial ends (null if not on trial)
    /// </summary>
    public DateTime? FreeTrialEndsAt { get; set; }

    /// <summary>
    /// Amount to be refunded (null if no refund pending)
    /// </summary>
    public decimal? AmountToRefund { get; set; }

    /// <summary>
    /// Navigation property to Subscription
    /// </summary>
    public virtual Subscription? Subscription { get; set; }
}
