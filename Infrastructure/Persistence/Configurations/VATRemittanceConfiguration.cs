using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class VATRemittanceConfiguration : IEntityTypeConfiguration<VATRemittance>
{
    public void Configure(EntityTypeBuilder<VATRemittance> builder)
    {
        builder.ToTable("VATRemittances");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TaxYear)
            .IsRequired();

        builder.Property(x => x.TaxFilingCaseId)
            .IsRequired();

        builder.Property(x => x.VatMonth)
            .IsRequired();

        builder.Property(x => x.VATRemittanceStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(VATRemittanceStatus.NotStarted);

        builder.Property(x => x.RemittanceDeadline)
            .IsRequired();

        builder.Property(x => x.FMTProcessingCutOff)
            .IsRequired();

        builder.Property(x => x.WarningThresholdDate)
            .IsRequired();

        builder.Property(x => x.LastUpdatedBy)
            .IsRequired(false);

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        // One unique row per (TaxFilingCaseId, TaxYear, VatMonth)
        builder.HasIndex(x => new { x.TaxFilingCaseId, x.TaxYear, x.VatMonth })
            .IsUnique()
            .HasDatabaseName("IX_VATRemittances_CaseId_Year_Month_Unique");

        builder.HasIndex(x => x.TaxFilingCaseId)
            .HasDatabaseName("IX_VATRemittances_TaxFilingCaseId");

        builder.HasIndex(x => x.VATRemittanceStatus)
            .HasDatabaseName("IX_VATRemittances_Status");

        // Ignore navigation property
        builder.Ignore(x => x.TaxFilingCase);
    }
}
