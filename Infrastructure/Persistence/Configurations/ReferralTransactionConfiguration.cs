using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for ReferralTransaction entity
/// REFACTORED: Maps directly to "ReferralTransactions" table (no separate ReferralTransactionDB model)
/// </summary>
public class ReferralTransactionConfiguration : IEntityTypeConfiguration<ReferralTransaction>
{
    public void Configure(EntityTypeBuilder<ReferralTransaction> builder)
    {
        builder.ToTable("ReferralTransactions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TransactionType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.ServiceType)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.Amount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(ReferralTransactionStatus.Pending);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.Notes)
            .HasMaxLength(500);

        // Indexes
        builder.HasIndex(x => x.ReferrerId)
            .HasDatabaseName("IX_ReferralTransactions_ReferrerId");

        builder.HasIndex(x => x.RefereeId)
            .HasDatabaseName("IX_ReferralTransactions_RefereeId");

        builder.HasIndex(x => x.Status)
            .HasDatabaseName("IX_ReferralTransactions_Status");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("IX_ReferralTransactions_CreatedAt");

        builder.HasIndex(x => x.ReferralTrackingId)
            .HasDatabaseName("IX_ReferralTransactions_ReferralTrackingId");

        // Relationships
        // Use shadow navigation (Domain entity doesn't reference Infrastructure)
        builder.HasOne<ReferralTracking>()
            .WithMany()
            .HasForeignKey(x => x.ReferralTrackingId)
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
        builder.Ignore(x => x.ReferralTracking);
        builder.Ignore(x => x.Referrer);
        builder.Ignore(x => x.Referee);
    }
}
