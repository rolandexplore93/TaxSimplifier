using Domain.Entities;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for ReferralCode entity
/// REFACTORED: Maps directly to "ReferralCodes" table (no separate ReferralCodeDB model)
/// </summary>
public class ReferralCodeConfiguration : IEntityTypeConfiguration<ReferralCode>
{
    public void Configure(EntityTypeBuilder<ReferralCode> builder)
    {
        builder.ToTable("ReferralCodes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.TimesUsed)
            .IsRequired()
            .HasDefaultValue(0);

        // Indexes
        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("IX_ReferralCodes_Code");

        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_ReferralCodes_UserId");

        builder.HasIndex(x => x.IsActive)
            .HasDatabaseName("IX_ReferralCodes_IsActive");

        // Relationships
        // Configure navigation property using shadow navigation (Domain entity doesn't reference Infrastructure)
        builder.HasOne<ApplicationIdentityUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Ignore navigation properties
        builder.Ignore(x => x.User);
        builder.Ignore(x => x.ReferralTrackings);
    }
}
