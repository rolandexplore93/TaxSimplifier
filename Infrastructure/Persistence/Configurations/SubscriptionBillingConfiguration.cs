using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class SubscriptionBillingConfiguration : IEntityTypeConfiguration<SubscriptionBilling>
{
    public void Configure(EntityTypeBuilder<SubscriptionBilling> builder)
    {
        builder.ToTable("SubscriptionBillings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.SubscriptionId)
            .IsRequired();

        builder.Property(x => x.BillingPlan)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Price)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.AmountPaid)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.BalanceRemaining)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.NextPaymentDueAt)
            .IsRequired(false);

        builder.Property(x => x.LastPaymentAt)
            .IsRequired(false);

        builder.Property(x => x.BillingStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.RefundedAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);

        builder.Property(x => x.FreeTrialEndsAt)
            .IsRequired(false);

        builder.Property(x => x.AmountToRefund)
            .HasColumnType("decimal(18,2)")
            .IsRequired(false);

        // Unique constraint - one billing record per subscription
        builder.HasIndex(x => x.SubscriptionId)
            .IsUnique()
            .HasDatabaseName("IX_SubscriptionBillings_SubscriptionId_Unique");

            // Indexes
        builder.HasIndex(x => x.BillingStatus)
            .HasDatabaseName("IX_SubscriptionBillings_BillingStatus");

        builder.HasIndex(x => x.NextPaymentDueAt)
            .HasDatabaseName("IX_SubscriptionBillings_NextPaymentDueAt")
            .HasFilter("[NextPaymentDueAt] IS NOT NULL");

        // Ignore navigation properties
        builder.Ignore(x => x.Subscription);
    }
}
