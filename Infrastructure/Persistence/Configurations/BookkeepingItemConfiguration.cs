using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class BookkeepingItemConfiguration : IEntityTypeConfiguration<BookkeepingItem>
{
    public void Configure(EntityTypeBuilder<BookkeepingItem> builder)
    {
        builder.ToTable("BookkeepingItems");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.BookkeepingId)
            .IsRequired();

        builder.Property(x => x.ItemName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Amount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.IsDeductible)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.ModifiedAt)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(x => x.BookkeepingId)
            .HasDatabaseName("IX_BookkeepingItems_BookkeepingId");

        builder.HasIndex(x => x.IsDeductible)
            .HasDatabaseName("IX_BookkeepingItems_IsDeductible")
            .HasFilter("[IsDeductible] IS NOT NULL");

        // Relationship
        builder.HasOne(x => x.Bookkeeping)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.BookkeepingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
