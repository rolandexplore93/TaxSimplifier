using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class TaxFilingCaseConfiguration : IEntityTypeConfiguration<TaxFilingCase>
{
    public void Configure(EntityTypeBuilder<TaxFilingCase> builder)
    {
        builder.ToTable("TaxFilingCases");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.InternalReferenceNo)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.SubscriptionId)
            .IsRequired();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.FMTClassId)
            .IsRequired();

        builder.Property(x => x.FirsReferenceNo)
            .HasMaxLength(50);

        builder.Property(x => x.SirsReferenceNo)
            .HasMaxLength(50);

        builder.Property(x => x.TaxYear)
            .IsRequired();

        builder.Property(x => x.TaxFilingStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.ClearedForTaxFiling)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.IsFromFreeTrial)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.BusinessName)
            .IsRequired(false)
            .HasMaxLength(200);

        builder.Property(x => x.AssignedTo)
            .IsRequired(false);

        builder.Property(x => x.AssignedAt)
            .IsRequired(false);

        builder.Property(x => x.AssignedBy)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);

        builder.Property(x => x.LastUpdatedBy)
            .IsRequired(false);

        builder.Property(x => x.VATRegistrationStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(VATRegistrationStatus.NotSet);

        // Unique constraint on InternalReferenceNo
        builder.HasIndex(x => x.InternalReferenceNo)
            .IsUnique()
            .HasDatabaseName("IX_TaxFilingCases_InternalReferenceNo_Unique");

        // Indexes
        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_TaxFilingCases_UserId");

        builder.HasIndex(x => x.SubscriptionId)
            .HasDatabaseName("IX_TaxFilingCases_SubscriptionId");

        builder.HasIndex(x => x.FMTClassId)
            .HasDatabaseName("IX_TaxFilingCases_FMTClassId");

        builder.HasIndex(x => x.TaxFilingStatus)
            .HasDatabaseName("IX_TaxFilingCases_TaxFilingStatus");

        builder.HasIndex(x => x.ClearedForTaxFiling)
            .HasDatabaseName("IX_TaxFilingCases_ClearedForTaxFiling");

        builder.HasIndex(x => x.TaxYear)
            .HasDatabaseName("IX_TaxFilingCases_TaxYear");

        builder.HasIndex(x => x.AssignedTo)
            .HasDatabaseName("IX_TaxFilingCases_AssignedTo")
            .HasFilter("[AssignedTo] IS NOT NULL");

        // Composite indexes
        builder.HasIndex(x => new { x.UserId, x.TaxYear })
            .HasDatabaseName("IX_TaxFilingCases_UserId_TaxYear");

        builder.HasIndex(x => new { x.UserId, x.TaxFilingStatus })
            .HasDatabaseName("IX_TaxFilingCases_UserId_TaxFilingStatus");

        // Navigation relationships
        builder.HasOne(x => x.Subscription)
            .WithMany()
            .HasForeignKey(x => x.SubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.FMTClass)
            .WithMany()
            .HasForeignKey(x => x.FMTClassId)
            .OnDelete(DeleteBehavior.Restrict);

        // Ignore navigations not mapped via EF (resolved through identity service)
        builder.Ignore(x => x.User);
        builder.Ignore(x => x.AssignedExpert);
    }
}
