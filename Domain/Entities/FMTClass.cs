using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Pricing class/tier for tax return services
/// </summary>
public class FMTClass : BaseEntity<Guid>
{
    public Guid Id { get; set; }

    /// <summary>
    /// Foreign key to TaxCategory
    /// </summary>
    public Guid TaxCategoryId { get; set; }

    /// <summary>
    /// Denormalized tax category name for query performance
    /// </summary>
    public string TaxCategoryName { get; set; }

    /// <summary>
    /// Denormalized tax category description for query performance
    /// </summary>
    public string? TaxCategoryDescription { get; set; }

    /// <summary>
    /// Class identifier (e.g., "Class A", "Class B", "Class C", "Class D")
    /// </summary>
    public string ClassName { get; set; }

    /// <summary>
    /// Marketing name for the plan (e.g., "Individual - Basic", "Small Company - Standard")
    /// </summary>
    public string PlanName { get; set; }
    public string? Description { get; set; }

    /// <summary>
    /// Minimum gross income for this pricing tier (inclusive)
    /// </summary>
    public decimal GrossIncomeFrom { get; set; }

    /// <summary>
    /// Maximum gross income for this pricing tier (inclusive)
    /// </summary>
    public decimal GrossIncomeTo { get; set; }

    /// <summary>
    /// Total cost when paid in 4 installments. Should be greater than or equal to CostForPayOnce
    /// </summary>
    public decimal CostForFourInstallment { get; set; }

    /// <summary>
    /// Discounted cost when paid in full (one-time payment)
    /// </summary>
    public decimal CostForPayOnce { get; set; }

    /// <summary>
    /// Unique identifier from TaxReturnsPackageKey enum
    /// </summary>
    public TaxReturnsPackageKey TaxReturnsPackageKey { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public Guid AddedBy { get; set; }

    public Guid? LastUpdatedBy { get; set; }

    /// <summary>
    /// Navigation property to parent TaxCategory
    /// </summary>
    public TaxCategory TaxCategory { get; set; } = null!;
}
