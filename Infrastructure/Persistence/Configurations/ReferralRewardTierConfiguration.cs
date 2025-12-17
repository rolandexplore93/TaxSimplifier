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
                Id = UUID.CreateVersion7(),
                ServiceType = ServiceType.Activation,
                RewardAmount = 100.00m,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                Description = "Bonus for referee activation"
            },
            new ReferralRewardTier
            {
                Id = UUID.CreateVersion7(),
                ServiceType = ServiceType.NIN,
                RewardAmount = 500.00m,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                Description = "Bonus for NIN subscription"
            },
            new ReferralRewardTier
            {
                Id = UUID.CreateVersion7(),
                ServiceType = ServiceType.TIN,
                RewardAmount = 500.00m,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                Description = "Bonus for TIN subscription"
            },
            new ReferralRewardTier
            {
                Id = UUID.CreateVersion7(),
                ServiceType = ServiceType.CAC,
                RewardAmount = 1000.00m,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                Description = "Bonus for CAC subscription"
            },
            new ReferralRewardTier
            {
                Id = UUID.CreateVersion7(),
                ServiceType = ServiceType.TaxReturns,
                RewardAmount = 750.00m,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                Description = "Bonus for Tax Returns subscription"
            }
        );
    }
}
