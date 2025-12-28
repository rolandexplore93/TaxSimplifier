using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// User subscription to a tax return service package
/// </summary>
public class Subscription : BaseEntity<Guid>
{
    public Guid Id { get; set; }

    /// <summary>
    /// User who owns this subscription
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// FMT Class/Package subscribed to (contains TaxCategory info)
    /// </summary>
    public Guid FMTClassId { get; set; }

    /// <summary>
    /// Type of service
    /// </summary>
    public ServiceType ServiceType { get; set; } = ServiceType.TaxReturns;

    /// <summary>
    /// Payment plan type (FreeTrial, Annual, Installment)
    /// </summary>
    public PlanType PlanType { get; set; }

    /// <summary>
    /// Current status of the subscription
    /// </summary>
    public SubscriptionStatus SubscriptionStatus { get; set; } = SubscriptionStatus.FreeTrial;

    /// <summary>
    /// When the subscription started
    /// </summary>
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the subscription ends/expires
    /// </summary>
    public DateTime EndsAt { get; set; }

    /// <summary>
    /// When the free trial ends (null if not on trial)
    /// </summary>
    public DateTime? FreeTrialEndsAt { get; set; }

    /// <summary>
    /// When the subscription was cancelled (null if active)
    /// </summary>
    public DateTime? CancelledAt { get; set; }

    /// <summary>
    /// When the subscription was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the subscription was last updated
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Tax year this subscription applies to
    /// </summary>
    public int TaxYear { get; set; }

    /// <summary>
    /// User who last updated this subscription
    /// </summary>
    public Guid? UpdatedByUserId { get; set; }

    /// <summary>
    /// Previous FMT Class if user upgraded/downgraded from another plan
    /// </summary>
    public Guid? PlanChangeFrom { get; set; }

    /// <summary>
    /// Target FMT Class if user is upgrading/downgrading to another plan
    /// </summary>
    public Guid? PlanChangeTo { get; set; }

    /// <summary>
    /// When the plan change will take effect (null if no pending change)
    /// </summary>
    public DateTime? PlanChangeOn { get; set; }

    /// <summary>
    /// Navigation property to User
    /// </summary>
    public virtual User? User { get; set; }

    /// <summary>
    /// Navigation property to FMTClass
    /// </summary>
    public virtual FMTClass? FMTClass { get; set; }
}
