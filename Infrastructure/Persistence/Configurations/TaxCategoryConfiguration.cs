using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for TaxCategory entity
/// </summary>
public class TaxCategoryConfiguration : IEntityTypeConfiguration<TaxCategory>
{
    public void Configure(EntityTypeBuilder<TaxCategory> builder)
    {
        builder.ToTable("TaxCategories");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.CategoryName)
        .IsRequired()
        .HasMaxLength(100);

        builder.Property(x => x.Description)
        .HasMaxLength(255);

        builder.Property(x => x.CreatedAt)
        .IsRequired();

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.AddedBy)
        .IsRequired();

        builder.Property(x => x.LastUpdatedBy);

        // Indexes
        builder.HasIndex(x => x.CategoryName)
            .IsUnique()
            .HasDatabaseName("IX_TaxCategories_CategoryName");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("IX_TaxCategories_CreatedAt");

        // Relationships
        builder.HasMany(x => x.FMTClasses)
            .WithOne(x => x.TaxCategory)
            .HasForeignKey(x => x.TaxCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
