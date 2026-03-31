using Domain.Common;

namespace Domain.Entities;

/// <summary>
/// Stores tax profile compliance data collected step-by-step for a tax filing case.
/// Individual flow: NIN -> TIN -> Address
/// Business/Company flow: CAC Registration No -> TIN -> Address
/// </summary>
public class TaxFilingProfileData : BaseEntity<Guid>
{
    private TaxFilingProfileData() { }

    public TaxFilingProfileData(Guid userId, Guid taxFilingCaseId)
    {
        Id = UUID.CreateVersion7();
        UserId = userId;
        TaxFilingCaseId = taxFilingCaseId;
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid TaxFilingCaseId { get; set; }

    /// <summary>
    /// National Identification Number (for individual tax profiles)
    /// </summary>
    public string? NIN { get; set; }

    /// <summary>
    /// Tax Identification Number (for both individual and business)
    /// </summary>
    public string? TIN { get; set; }

    /// <summary>
    /// CAC Registration Number (for business/company tax profiles)
    /// </summary>
    public string? CACRegistrationNo { get; set; }

    /// <summary>
    /// Street address
    /// </summary>
    public string? Address { get; set; }

    /// <summary>
    /// LGA, City, or Town
    /// </summary>
    public string? City { get; set; }

    /// <summary>
    /// State or province
    /// </summary>
    public string? State { get; set; }
    public string? Country { get; set; }

    /// <summary>
    /// Zip code or postal code (optional)
    /// </summary>
    public string? ZipCode { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
