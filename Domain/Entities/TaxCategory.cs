namespace Domain.Entities;

/// <summary>
/// Tax category (e.g., PIT - Personal Income Tax, CIT - Company Income Tax)
/// </summary>
public class TaxCategory : BaseEntity<Guid>
{
    public Guid Id { get; set; }
    public string CategoryName { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public Guid AddedBy { get; set; }
    public Guid? LastUpdatedBy { get; set; }

    /// <summary>
    /// Navigation property to FMT Classes under this category
    /// </summary>
    public ICollection<FMTClass> FMTClasses { get; set; } = new List<FMTClass>();
}
