using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class BankStatementConfiguration : IEntityTypeConfiguration<BankStatement>
{
    public void Configure(EntityTypeBuilder<BankStatement> builder)
    {
        builder.ToTable("BankStatements");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.TaxFilingCaseId)
            .IsRequired();

        builder.Property(x => x.Month)
            .IsRequired();

        builder.Property(x => x.Year)
            .IsRequired();

        builder.Property(x => x.BankName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.AccountNumberLast4)
            .HasMaxLength(4);

        builder.Property(x => x.FileUrl)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.FileType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.OriginalFileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.FileSizeInBytes)
            .IsRequired();

        builder.Property(x => x.CloudinaryPublicId)
            .HasMaxLength(200);

        builder.Property(x => x.StorageProvider)
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue("Cloudinary");

        builder.Property(x => x.IsFileDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.IsReconciled)
            .IsRequired(false);

        builder.Property(x => x.ReconciledBy)
            .IsRequired(false);

        builder.Property(x => x.ReconciledAt)
            .IsRequired(false);

        builder.Property(x => x.ReconciliationNotes)
            .HasMaxLength(1000);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UploadedByUserId)
            .IsRequired();

        // Indexes
        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_BankStatements_UserId");

        builder.HasIndex(x => x.TaxFilingCaseId)
            .HasDatabaseName("IX_BankStatements_TaxFilingCaseId");

        builder.HasIndex(x => new { x.Year, x.Month })
            .HasDatabaseName("IX_BankStatements_Year_Month");

        builder.HasIndex(x => x.IsReconciled)
            .HasDatabaseName("IX_BankStatements_IsReconciled")
            .HasFilter("[IsReconciled] IS NOT NULL");

        builder.HasIndex(x => x.ReconciledBy)
            .HasDatabaseName("IX_BankStatements_ReconciledBy")
            .HasFilter("[ReconciledBy] IS NOT NULL");

        // Composite indexes
        builder.HasIndex(x => new { x.TaxFilingCaseId, x.Year, x.Month })
            .HasDatabaseName("IX_BankStatements_TaxFilingCaseId_Year_Month")
            .IsUnique()
            .HasFilter("[IsFileDeleted] = 0");

        builder.HasIndex(x => new { x.UserId, x.IsReconciled })
            .HasDatabaseName("IX_BankStatements_UserId_IsReconciled");

        // Ignore navigation properties
        builder.Ignore(x => x.User);
        builder.Ignore(x => x.TaxFilingCase);
        builder.Ignore(x => x.UploadedByUser);
        builder.Ignore(x => x.ReconcilerExpert);
    }
}
