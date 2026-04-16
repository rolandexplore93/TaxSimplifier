using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class FeatureEntitlementConfiguration : IEntityTypeConfiguration<FeatureEntitlement>
{
    public void Configure(EntityTypeBuilder<FeatureEntitlement> builder)
    {
        builder.ToTable("FeatureEntitlements");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
         .IsRequired();

        builder.Property(x => x.SubscriptionId)
            .IsRequired();

        builder.Property(x => x.TaxFilingCaseId)
            .IsRequired(false);

        builder.Property(x => x.FeatureKey)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.IsEnabled)
            .IsRequired();

        builder.Property(x => x.UsageLimit)
            .IsRequired(false);

        builder.Property(x => x.UsedCount)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.PeriodStarts)
            .IsRequired();

        builder.Property(x => x.PeriodEnd)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_FeatureEntitlements_UserId");

        builder.HasIndex(x => x.SubscriptionId)
            .HasDatabaseName("IX_FeatureEntitlements_SubscriptionId");

        builder.HasIndex(x => x.TaxFilingCaseId)
            .HasDatabaseName("IX_FeatureEntitlements_TaxFilingCaseId")
            .HasFilter("[TaxFilingCaseId] IS NOT NULL");

        builder.HasIndex(x => x.FeatureKey)
            .HasDatabaseName("IX_FeatureEntitlements_FeatureKey");

        builder.HasIndex(x => x.IsEnabled)
            .HasDatabaseName("IX_FeatureEntitlements_IsEnabled");

        builder.HasIndex(x => x.PeriodEnd)
            .HasDatabaseName("IX_FeatureEntitlements_PeriodEnd")
            .HasFilter("[PeriodEnd] IS NOT NULL");

        // Composite indexes
        builder.HasIndex(x => new { x.UserId, x.FeatureKey })
            .HasDatabaseName("IX_FeatureEntitlements_UserId_FeatureKey");

        builder.HasIndex(x => new { x.SubscriptionId, x.FeatureKey })
            .IsUnique()
            .HasDatabaseName("IX_FeatureEntitlements_SubscriptionId_FeatureKey_Unique");

        // Ignore navigation properties
        builder.Ignore(x => x.User);
        builder.Ignore(x => x.Subscription);
        builder.Ignore(x => x.TaxFilingCase);
    }
}
