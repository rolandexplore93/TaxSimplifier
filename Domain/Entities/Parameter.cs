using Domain.Common;

namespace Domain.Entities;

public class Parameter : BaseEntity<Guid>
{
    public Guid Id { get; set; }

    /// <summary>
    /// Service category — mirrors the ServiceType enum value as a string
    /// </summary>
    public string Category { get; set; } = string.Empty;
    public string? SubCategory { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    private Parameter() { }

    public Parameter(string category, string? subCategory, string name, string value, string? description = null)
    {
        Id = UUID.CreateVersion7();
        Category = category;
        SubCategory = subCategory;
        Name = name;
        Value = value;
        Description = description;
        CreatedAt = DateTime.UtcNow;
    }
}

