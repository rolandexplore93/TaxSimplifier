using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class TaxFilingProfileDataConfiguration : IEntityTypeConfiguration<TaxFilingProfileData>
{
    public void Configure(EntityTypeBuilder<TaxFilingProfileData> builder)
    {
        builder.ToTable("TaxFilingProfileData");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.TaxFilingCaseId)
            .IsRequired();

        builder.Property(x => x.NIN)
            .IsRequired(false)
            .HasMaxLength(20);

        builder.Property(x => x.TIN)
            .IsRequired(false)
            .HasMaxLength(20);

        builder.Property(x => x.CACRegistrationNo)
            .IsRequired(false)
            .HasMaxLength(20);

        builder.Property(x => x.Address)
            .IsRequired(false)
            .HasMaxLength(300);

        builder.Property(x => x.City)
            .IsRequired(false)
            .HasMaxLength(100);

        builder.Property(x => x.State)
            .IsRequired(false)
            .HasMaxLength(100);

        builder.Property(x => x.Country)
            .IsRequired(false)
            .HasMaxLength(100);

        builder.Property(x => x.ZipCode)
            .IsRequired(false)
            .HasMaxLength(20);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);

        // One-to-one with TaxFilingCase
        builder.HasIndex(x => x.TaxFilingCaseId)
            .IsUnique()
            .HasDatabaseName("IX_TaxFilingProfileData_TaxFilingCaseId_Unique");

        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_TaxFilingProfileData_UserId");
    }
}
