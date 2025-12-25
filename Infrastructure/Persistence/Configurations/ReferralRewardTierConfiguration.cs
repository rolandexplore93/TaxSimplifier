using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for ReferralRewardTier entity
/// REFACTORED: Maps directly to "ReferralRewardTiers" table (no separate ReferralRewardTierDB model)
/// </summary>
public class ReferralRewardTierConfiguration : IEntityTypeConfiguration<ReferralRewardTier>
{
    public void Configure(EntityTypeBuilder<ReferralRewardTier> builder)
    {
        builder.ToTable("ReferralRewardTiers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ServiceType)
            .IsRequired()
            .HasConversion<string>() // Store enum as string
            .HasMaxLength(50);

        builder.Property(x => x.RewardAmount)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        // Indexes
        builder.HasIndex(x => x.ServiceType)
            .HasDatabaseName("IX_ReferralRewardTiers_ServiceType");

        builder.HasIndex(x => x.IsActive)
            .HasDatabaseName("IX_ReferralRewardTiers_IsActive");

        // Seed data (default reward tiers)
        builder.HasData(
          new ReferralRewardTier
          {
              Id = Guid.Parse("019b2ef8-3d3e-7927-ab3e-878af337fe51"),
              ServiceType = ServiceType.Activation,
              RewardAmount = 100.00m,
              IsActive = true,
              CreatedAt = new DateTime(2025, 12, 18, 0, 59, 39, 198, DateTimeKind.Utc).AddTicks(6957),
              Description = "Bonus for referee activation"
          },
          new ReferralRewardTier
          {
              Id = Guid.Parse("019b2ef8-3d3e-7af1-9297-ae64730b05bd"),
              ServiceType = ServiceType.NIN,
              RewardAmount = 500.00m,
              IsActive = true,
              CreatedAt = new DateTime(2025, 12, 18, 0, 59, 39, 198, DateTimeKind.Utc).AddTicks(6962),
              Description = "Bonus for NIN subscription"
          },
          new ReferralRewardTier
          {
              Id = Guid.Parse("019b2ef8-3d3e-740d-981f-d2680c65222e"),
              ServiceType = ServiceType.TIN,
              RewardAmount = 500.00m,
              IsActive = true,
              CreatedAt = new DateTime(2025, 12, 18, 0, 59, 39, 198, DateTimeKind.Utc).AddTicks(6967),
              Description = "Bonus for TIN subscription"
          },
          new ReferralRewardTier
          {
              Id = Guid.Parse("019b2ef8-3d3e-7785-a979-298736f505e2"),
              ServiceType = ServiceType.CAC,
              RewardAmount = 1000.00m,
              IsActive = true,
              CreatedAt = new DateTime(2025, 12, 18, 0, 59, 39, 198, DateTimeKind.Utc).AddTicks(6971),
              Description = "Bonus for CAC subscription"
          },
          new ReferralRewardTier
          {
              Id = Guid.Parse("019b2ef8-3d3e-722a-96bc-8ce649bd2edf"),
              ServiceType = ServiceType.TaxReturns,
              RewardAmount = 750.00m,
              IsActive = true,
              CreatedAt = new DateTime(2025, 12, 18, 0, 59, 39, 198, DateTimeKind.Utc).AddTicks(6975),
              Description = "Bonus for Tax Returns subscription"
          }
        );
    }
}
