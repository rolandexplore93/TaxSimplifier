using Domain.Entities;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for ReferralTracking entity
/// REFACTORED: Maps directly to "ReferralTrackings" table (no separate ReferralTrackingDB model)
/// </summary>
public class ReferralTrackingConfiguration : IEntityTypeConfiguration<ReferralTracking>
{
    public void Configure(EntityTypeBuilder<ReferralTracking> builder)
    {
        builder.ToTable("ReferralTrackings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ReferralCode)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.ActivationBonusCredited)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.ActivationBonusAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.TotalBonusEarned)
            .IsRequired()
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0);

        builder.Property(x => x.TotalSubscriptionCount)
            .IsRequired()
            .HasDefaultValue(0);

        // Indexes
        builder.HasIndex(x => x.ReferrerId)
            .HasDatabaseName("IX_ReferralTrackings_ReferrerId");

        builder.HasIndex(x => x.RefereeId)
            .IsUnique()
            .HasDatabaseName("IX_ReferralTrackings_RefereeId");

        builder.HasIndex(x => x.ReferralCodeId)
            .HasDatabaseName("IX_ReferralTrackings_ReferralCodeId");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("IX_ReferralTrackings_CreatedAt");

        // Relationships
        // Use shadow navigation (Domain entity doesn't reference Infrastructure)
        builder.HasOne<ReferralCode>()
            .WithMany()
            .HasForeignKey(x => x.ReferralCodeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationIdentityUser>()
            .WithMany()
            .HasForeignKey(x => x.ReferrerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationIdentityUser>()
            .WithMany()
            .HasForeignKey(x => x.RefereeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Ignore navigation properties
        builder.Ignore(x => x.ReferralCodeEntity);
        builder.Ignore(x => x.Referrer);
        builder.Ignore(x => x.Referee);
        builder.Ignore(x => x.Transactions);
    }
}
