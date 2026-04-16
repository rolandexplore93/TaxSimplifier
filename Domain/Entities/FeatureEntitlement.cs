using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Feature entitlements for a subscription (what features the user has access to)
/// </summary>
public class FeatureEntitlement : BaseEntity<Guid>
{
    public Guid Id { get; set; }

    /// <summary>
    /// User this entitlement belongs to
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Subscription this entitlement is tied to
    /// </summary>
    public Guid SubscriptionId { get; set; }

    /// <summary>
    /// Tax filing case this entitlement applies to (operational context)
    /// </summary>
    public Guid? TaxFilingCaseId { get; set; }

    /// <summary>
    /// Feature identifier
    /// </summary>
    public FeatureKey FeatureKey { get; set; }

    /// <summary>
    /// Whether this feature is currently enabled
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Usage limit for this feature (null means unlimited)
    /// </summary>
    public int? UsageLimit { get; set; }

    /// <summary>
    /// How many times this feature has been used
    /// </summary>
    public int UsedCount { get; set; }

    /// <summary>
    /// When this entitlement period starts
    /// </summary>
    public DateTime PeriodStarts { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this entitlement period ends (null means no expiration)
    /// </summary>
    public DateTime? PeriodEnd { get; set; }

    /// <summary>
    /// When the entitlement was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the entitlement was last updated
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Navigation property to User
    /// </summary>
    public virtual User? User { get; set; }

    /// <summary>
    /// Navigation property to Subscription
    /// </summary>
    public virtual Subscription? Subscription { get; set; }

    /// <summary>
    /// Navigation property to TaxFilingCase
    /// </summary>
    public virtual TaxFilingCase? TaxFilingCase { get; set; }
}
