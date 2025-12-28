using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for FMTClass entity
/// </summary>
public class FMTClassConfiguration : IEntityTypeConfiguration<FMTClass>
{
    public void Configure(EntityTypeBuilder<FMTClass> builder)
    {
        builder.ToTable("FMTClasses");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TaxCategoryId)
        .IsRequired();

        builder.Property(x => x.TaxCategoryName)
        .IsRequired()
        .HasMaxLength(100);

        builder.Property(x => x.TaxCategoryDescription)
        .HasMaxLength(255);

        builder.Property(x => x.ClassName)
        .IsRequired()
        .HasMaxLength(50);

        builder.Property(x => x.PlanName)
        .IsRequired()
        .HasMaxLength(50);

        builder.Property(x => x.Description)
        .HasMaxLength(200);

        builder.Property(x => x.GrossIncomeFrom)
        .IsRequired()
        .HasPrecision(18, 2);

        builder.Property(x => x.GrossIncomeTo)
        .IsRequired()
        .HasPrecision(18, 2);

        builder.Property(x => x.CostForFourInstallment)
        .IsRequired()
        .HasPrecision(18, 2);

        builder.Property(x => x.CostForPayOnce)
        .IsRequired()
        .HasPrecision(18, 2);

        builder.Property(x => x.TaxReturnsPackageKey)
        .IsRequired()
        .HasConversion<int>();

        builder.Property(x => x.CreatedAt)
        .IsRequired();

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.AddedBy)
        .IsRequired();

        builder.Property(x => x.LastUpdatedBy);

        // Indexes
        builder.HasIndex(x => x.TaxCategoryId)
        .HasDatabaseName("IX_FMTClasses_TaxCategoryId");

        builder.HasIndex(x => x.TaxReturnsPackageKey)
        .IsUnique()
        .HasDatabaseName("IX_FMTClasses_TaxReturnsPackageKey");

        builder.HasIndex(x => new { x.TaxCategoryId, x.GrossIncomeFrom })
        .HasDatabaseName("IX_FMTClasses_Category_Income");

        builder.HasIndex(x => x.CreatedAt)
        .HasDatabaseName("IX_FMTClasses_CreatedAt");

        // Check constraints
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_FMTClasses_GrossIncome_Range",
            "GrossIncomeTo > GrossIncomeFrom"));

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_FMTClasses_Cost_Positive",
            "CostForFourInstallment >= 0 AND CostForPayOnce >= 0"));

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_FMTClasses_Cost_Installment",
            "CostForFourInstallment >= CostForPayOnce"));
    }
}
