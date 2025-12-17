using Domain.Entities;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for RefreshToken entity
/// Maps directly to "RefreshTokens" table (no separate RefreshTokenDB model)
/// </summary>
public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Token)
        .IsRequired()
        .HasMaxLength(500);

        builder.Property(r => r.CreatedByIp)
        .IsRequired()
        .HasMaxLength(50);

        builder.Property(r => r.RevokedByIp)
        .HasMaxLength(50);

        builder.Property(r => r.ReplacedByToken)
        .HasMaxLength(500);

        builder.Property(r => r.ReasonRevoked)
        .HasMaxLength(255);

        builder.Property(r => r.ExpiresAt)
        .IsRequired();

        builder.Property(r => r.CreatedAt)
        .IsRequired();

        // Indexes
        builder.HasIndex(r => r.Token)
        .IsUnique()
        .HasDatabaseName("IX_RefreshTokens_Token");

        builder.HasIndex(r => r.UserId)
        .HasDatabaseName("IX_RefreshTokens_UserId");

        // Relationships
        // Configure navigation property here (Domain entity doesn't reference Infrastructure)
        builder.HasOne<ApplicationIdentityUser>()
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Ignore computed properties (marked with [NotMapped] in entity)
        builder.Ignore(r => r.IsExpired);
        builder.Ignore(r => r.IsRevoked);
        builder.Ignore(r => r.IsActive);
    }
}
