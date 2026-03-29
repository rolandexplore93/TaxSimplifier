using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Tax filing case/record for a user's tax return
/// </summary>
public class TaxFilingCase : BaseEntity<Guid>
{
    public Guid Id { get; set; }

    /// <summary>
    /// Unique internal reference number for tracking (e.g., TAXFILE-2026-000001)
    /// </summary>
    public string InternalReferenceNo { get; set; }

    /// <summary>
    /// Subscription this tax filing belongs to
    /// </summary>
    public Guid SubscriptionId { get; set; }

    /// <summary>
    /// User who owns this tax filing case
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// FMT Class/Package for this filing
    /// </summary>
    public Guid FMTClassId { get; set; }

    /// <summary>
    /// FIRS reference number (nullable - assigned after filing)
    /// </summary>
    public string? FirsReferenceNo { get; set; }

    /// <summary>
    /// SIRS reference number (nullable - for state tax)
    /// </summary>
    public string? SirsReferenceNo { get; set; }

    /// <summary>
    /// Tax year this filing is for
    /// </summary>
    public int TaxYear { get; set; }

    /// <summary>
    /// Current status of the tax filing
    /// </summary>
    public TaxFilingStatus TaxFilingStatus { get; set; } = TaxFilingStatus.NotStarted;

    /// <summary>
    /// Whether user is cleared to proceed with filing
    /// </summary>
    public ClearedForTaxFiling ClearedForTaxFiling { get; set; } = ClearedForTaxFiling.NotCleared;

    /// <summary>
    /// Indicates this case was originally created via a free trial.
    /// Immutable flag — survives subscription upgrades so we can enforce "one free trial per category, ever".
    /// </summary>
    public bool IsFromFreeTrial { get; set; }

    /// <summary>
    /// Business or company name — required for PIT_Business/CIT_Company.
    /// Used for uniqueness check (one plan per BusinessName per user per year).
    /// </summary>
    public string? BusinessName { get; set; }

    /// <summary>
    /// Tax Identification Number (nullable) - To be collected after profile activation
    /// </summary>
    public string? TIN { get; set; }

    /// <summary>
    /// CAC Registration Number (nullable - for companies)
    /// </summary>
    public string? CACNo { get; set; }

    /// <summary>
    /// National Identification Number (nullable)
    /// </summary>
    public string? NIN { get; set; }

    /// <summary>
    /// Bank Verification Number (nullable)
    /// </summary>
    public string? BVN { get; set; }

    /// <summary>
    /// Tax expert assigned to this case (nullable)
    /// </summary>
    public Guid? AssignedTo { get; set; }

    /// <summary>
    /// When the case was assigned to an expert
    /// </summary>
    public DateTime? AssignedAt { get; set; }

    /// <summary>
    /// Who assigned the case
    /// </summary>
    public Guid? AssignedBy { get; set; }

    /// <summary>
    /// When the tax filing case was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the case was last updated
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Who last updated the case
    /// </summary>
    public Guid? LastUpdatedBy { get; set; }

    /// <summary>
    /// Navigation property to Subscription
    /// </summary>
    public virtual Subscription? Subscription { get; set; }

    /// <summary>
    /// Navigation property to User
    /// </summary>
    public virtual User? User { get; set; }

    /// <summary>
    /// Navigation property to FMTClass
    /// </summary>
    public virtual FMTClass? FMTClass { get; set; }

    /// <summary>
    /// Navigation property to assigned tax expert
    /// </summary>
    public virtual User? AssignedExpert { get; set; }
}
