using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class CouponCodeConfiguration : IEntityTypeConfiguration<CouponCode>
{
    public void Configure(EntityTypeBuilder<CouponCode> builder)
    {
        builder.ToTable("CouponCodes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.DiscountType)
            .IsRequired();

        builder.Property(x => x.DiscountValue)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(x => x.ApplicableService)
            .IsRequired();

        builder.Property(x => x.ValidFrom)
            .IsRequired();

        builder.Property(x => x.ValidTo)
            .IsRequired();

        builder.Property(x => x.MaxUsage)
            .IsRequired(false);

        builder.Property(x => x.UsagePerUser)
            .IsRequired(false);

        builder.Property(x => x.CurrentUsageCount)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.ModifiedAt)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("IX_CouponCodes_Code");

        builder.HasIndex(x => x.IsActive)
            .HasDatabaseName("IX_CouponCodes_IsActive");

        builder.HasIndex(x => x.ApplicableService)
            .HasDatabaseName("IX_CouponCodes_ApplicableService");

        builder.HasIndex(x => new { x.ValidFrom, x.ValidTo })
            .HasDatabaseName("IX_CouponCodes_ValidFrom_ValidTo");

        builder.HasIndex(x => new { x.Code, x.IsActive })
            .HasDatabaseName("IX_CouponCodes_Code_IsActive");
    }
}
