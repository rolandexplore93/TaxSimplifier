using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class BookkeepingConfiguration : IEntityTypeConfiguration<Bookkeeping>
{
    public void Configure(EntityTypeBuilder<Bookkeeping> builder)
    {
        builder.ToTable("Bookkeepings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.TaxFilingCaseId)
            .IsRequired();

        builder.Property(x => x.BookkeepingType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.EntryMethod)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasSentinel((EntryMethod)(-1)) // Sentinel value for uninitialized state
            .HasDefaultValue(EntryMethod.Manual);

        builder.Property(x => x.Category)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        builder.Property(x => x.NumberOfItems)
            .IsRequired(false);

        builder.Property(x => x.SubtotalAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.VATAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.TotalAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.Currency)
            .IsRequired()
            .HasMaxLength(3)
            .HasDefaultValue("NGN");

        builder.Property(x => x.ConversionRate)
            .HasColumnType("decimal(18,6)");

        builder.Property(x => x.SubtotalAmountNaira)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.VATAmountNaira)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.TotalAmountNaira)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.TransactionDate)
            .IsRequired();

        builder.Property(x => x.IsFileUploaded)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.ModifiedAt)
            .IsRequired(false);

        builder.Property(x => x.SourceOfIncome)
            .HasMaxLength(100);

        builder.Property(x => x.CountryOfIncomeSource)
            .HasMaxLength(50);

        builder.Property(x => x.HasDeductibleItems)
            .IsRequired(false);

        builder.Property(x => x.IsReconciled)
            .IsRequired(false);

        builder.Property(x => x.PaymentMethod)
            .IsRequired(false)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.Vendor)
            .IsRequired(false)
            .HasMaxLength(200);

        builder.Property(x => x.BookkeepingEntryStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(BookkeepingEntryStatus.Draft);

        // Indexes
        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_Bookkeepings_UserId");

        builder.HasIndex(x => x.TaxFilingCaseId)
            .HasDatabaseName("IX_Bookkeepings_TaxFilingCaseId");

        builder.HasIndex(x => x.BookkeepingType)
            .HasDatabaseName("IX_Bookkeepings_BookkeepingType");

        builder.HasIndex(x => x.TransactionDate)
            .HasDatabaseName("IX_Bookkeepings_TransactionDate");

        builder.HasIndex(x => x.IsReconciled)
            .HasDatabaseName("IX_Bookkeepings_IsReconciled")
            .HasFilter("[IsReconciled] IS NOT NULL");

        builder.HasIndex(x => x.HasDeductibleItems)
            .HasDatabaseName("IX_Bookkeepings_HasDeductibleItems")
            .HasFilter("[HasDeductibleItems] IS NOT NULL");

        // Composite indexes
        builder.HasIndex(x => new { x.UserId, x.TaxFilingCaseId })
            .HasDatabaseName("IX_Bookkeepings_UserId_TaxFilingCaseId");

        builder.HasIndex(x => new { x.TaxFilingCaseId, x.BookkeepingType })
            .HasDatabaseName("IX_Bookkeepings_TaxFilingCaseId_BookkeepingType");

        // Ignore navigation properties
        builder.Ignore(x => x.User);
        builder.Ignore(x => x.TaxFilingCase);
    }
}
