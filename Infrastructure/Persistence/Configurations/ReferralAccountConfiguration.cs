using Domain.Entities;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for ReferralAccount entity
/// REFACTORED: Maps directly to "ReferralAccounts" table (no separate ReferralAccountDB model)
/// </summary>
public class ReferralAccountConfiguration : IEntityTypeConfiguration<ReferralAccount>
{
    public void Configure(EntityTypeBuilder<ReferralAccount> builder)
    {
        builder.ToTable("ReferralAccounts", t =>
        {
            // Business rule constraints
            t.HasCheckConstraint(
                "CK_ReferralAccounts_AvailableBalance_NonNegative",
                "AvailableBalance >= 0");

            t.HasCheckConstraint(
                "CK_ReferralAccounts_TotalEarned_Consistent",
                "TotalEarned >= TotalWithdrawn");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.PendingBalance)
            .IsRequired()
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0);

        builder.Property(x => x.AvailableBalance)
            .IsRequired()
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0);

        builder.Property(x => x.TotalEarned)
            .IsRequired()
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0);

        builder.Property(x => x.TotalWithdrawn)
            .IsRequired()
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0);

        builder.Property(x => x.TotalReferrals)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.ActiveReferrals)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex(x => x.UserId)
            .IsUnique()
            .HasDatabaseName("IX_ReferralAccounts_UserId");

        // Relationships
        // Use shadow navigation (Domain entity doesn't reference Infrastructure)
        builder.HasOne<ApplicationIdentityUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Ignore navigation properties
        builder.Ignore(x => x.User);
    }
}