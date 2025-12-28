using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("Subscriptions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.FMTClassId)
            .IsRequired();

        builder.Property(x => x.ServiceType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.PlanType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.SubscriptionStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.StartedAt)
            .IsRequired();

        builder.Property(x => x.EndsAt)
            .IsRequired();

        builder.Property(x => x.FreeTrialEndsAt)
            .IsRequired(false);

        builder.Property(x => x.CancelledAt)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false);

        builder.Property(x => x.TaxYear)
            .IsRequired();

        builder.Property(x => x.UpdatedByUserId)
            .IsRequired(false);

        builder.Property(x => x.PlanChangeFrom)
            .IsRequired(false);

        builder.Property(x => x.PlanChangeTo)
            .IsRequired(false);

        builder.Property(x => x.PlanChangeOn)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_Subscriptions_UserId");

        builder.HasIndex(x => x.FMTClassId)
            .HasDatabaseName("IX_Subscriptions_FMTClassId");

        builder.HasIndex(x => x.SubscriptionStatus)
            .HasDatabaseName("IX_Subscriptions_SubscriptionStatus");

        builder.HasIndex(x => x.TaxYear)
            .HasDatabaseName("IX_Subscriptions_TaxYear");

        builder.HasIndex(x => x.EndsAt)
            .HasDatabaseName("IX_Subscriptions_EndsAt");

        // Composite indexes
        builder.HasIndex(x => new { x.UserId, x.TaxYear })
            .HasDatabaseName("IX_Subscriptions_UserId_TaxYear");

        builder.HasIndex(x => new { x.UserId, x.SubscriptionStatus })
            .HasDatabaseName("IX_Subscriptions_UserId_SubscriptionStatus");

        // Ignore navigation properties
        builder.Ignore(x => x.User);
        builder.Ignore(x => x.FMTClass);
    }
}
