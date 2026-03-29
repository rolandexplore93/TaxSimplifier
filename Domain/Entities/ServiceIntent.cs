using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Captures user intent when registering from a non-register path
/// </summary>
public class ServiceIntent : BaseEntity<Guid>
{
    public Guid Id { get; set; }

    /// <summary>
    /// User who registered with this intent
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Type of service the user intended to purchase
    /// </summary>
    public ServiceType ServiceType { get; set; }

    /// <summary>
    /// Selected package for the service (TaxReturnsPackageKey for Tax Returns, other enums for other services)
    /// Stored as integer to accommodate different package types
    /// </summary>
    public int SelectedPackage { get; set; }

    /// <summary>
    /// Payment plan type selected by the user
    /// </summary>
    public PlanType PlanType { get; set; }

    /// <summary>
    /// Current status of this service intent
    /// </summary>
    public ServiceIntentStatus Status { get; set; } = ServiceIntentStatus.Pending;

    /// <summary>
    /// When the intent was created (user registration time)
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this intent expires null (no expiration)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// When the intent was converted to an actual subscription/purchase
    /// </summary>
    public DateTime? ConvertedAt { get; set; }

    /// <summary>
    /// Reference to the subscription if converted
    /// </summary>
    public Guid? SubscriptionId { get; set; }

    /// <summary>
    /// Business or company name — required for PIT_Business/CIT_Company packages.
    /// </summary>
    public string? BusinessName { get; set; }

    /// <summary>
    /// Navigation property to User
    /// </summary>
    public virtual User? User { get; set; }
}
