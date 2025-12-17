using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Configuration table for referral reward amounts per service type
/// Allows flexible, database-driven reward configuration
/// </summary>
public class ReferralRewardTier : BaseEntity<Guid>
{
    /// <summary>
    /// Type of service (Activation, NIN, TIN, CAC, TaxReturns)
    /// </summary>
    public ServiceType ServiceType { get; set; }

    /// <summary>
    /// Reward amount in NGN when referee subscribes to this service
    /// </summary>
    public decimal RewardAmount { get; set; }

    /// <summary>
    /// Whether this reward tier is currently active
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// When this tier was created
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When this tier was last updated
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Optional description for admin reference
    /// </summary>
    public string? Description { get; set; }
}
