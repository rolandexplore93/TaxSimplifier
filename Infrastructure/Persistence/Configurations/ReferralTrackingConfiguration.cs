using Domain.Entities;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for ReferralTracking entity
/// Tracks referral bonus transactions (activation bonus, subscription bonus, etc.)
/// </summary>
public class ReferralTrackingConfiguration : IEntityTypeConfiguration<ReferralTracking>
{
    public void Configure(EntityTypeBuilder<ReferralTracking> builder)
    {
        builder.ToTable("ReferralTrackings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.ReferralCode)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(x => x.ReferThisUser)
            .IsRequired();

        builder.Property(x => x.ReferralBonusType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.ServiceType)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.SubscriptionId)
            .IsRequired(false);

        builder.Property(x => x.BonusAmountEarned)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.BonusCreditedAt)
            .IsRequired(false);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Notes)
            .HasMaxLength(500);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_ReferralTrackings_UserId");

        builder.HasIndex(x => x.ReferThisUser)
            .HasDatabaseName("IX_ReferralTrackings_ReferThisUser");

        builder.HasIndex(x => x.ReferralBonusType)
            .HasDatabaseName("IX_ReferralTrackings_ReferralBonusType");

        builder.HasIndex(x => x.Status)
            .HasDatabaseName("IX_ReferralTrackings_Status");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("IX_ReferralTrackings_CreatedAt");

        builder.HasIndex(x => x.SubscriptionId)
            .HasDatabaseName("IX_ReferralTrackings_SubscriptionId")
            .HasFilter("[SubscriptionId] IS NOT NULL");

        builder.HasIndex(x => new { x.UserId, x.ReferThisUser, x.ReferralBonusType })
            .HasDatabaseName("IX_ReferralTrackings_User_Referee_BonusType");

        // Relationships
        builder.HasOne<ApplicationIdentityUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationIdentityUser>()
            .WithMany()
            .HasForeignKey(x => x.ReferThisUser)
            .OnDelete(DeleteBehavior.Restrict);

        // Ignore navigation properties
        builder.Ignore(x => x.User);
        builder.Ignore(x => x.ReferredUser);
    }
}
