using Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class ApplicationDbContext : IdentityDbContext<ApplicationIdentityUser, IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<WaitlistDB> Waitlists { get; set; }
    public DbSet<AuditLogDB> AuditLogs { get; set; }
    public DbSet<RefreshTokenDB> RefreshTokens { get; set; }
    public DbSet<SeedHistoryDB> SeedHistories { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // RefreshToken configuration
        builder.Entity<RefreshTokenDB>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Token).IsRequired().HasMaxLength(500);
            entity.Property(e => e.CreatedByIp).HasMaxLength(50);
            entity.Property(e => e.RevokedByIp).HasMaxLength(50);
            entity.Property(e => e.ReplacedByToken).HasMaxLength(500);
            entity.Property(e => e.ReasonRevoked).HasMaxLength(255);

            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => e.UserId);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // AuditLog configuration
        builder.Entity<AuditLogDB>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Timestamp);
            entity.Property(e => e.ActionTag).IsRequired().HasMaxLength(100);
            entity.Property(e => e.UserId).HasMaxLength(100);
            entity.Property(e => e.UserEmail).HasMaxLength(100);
            entity.Property(e => e.UserRoles).HasMaxLength(100);
            entity.Property(e => e.IpAddress).HasMaxLength(50);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.Property(e => e.TaxProfileId).HasMaxLength(100);
            entity.Property(e => e.RequestObject).HasMaxLength(4000);
            entity.Property(e => e.Severity).HasMaxLength(100);

            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.ActionTag);
            entity.HasIndex(e => new { e.UserId, e.Timestamp });
            entity.HasIndex(e => new { e.UserEmail, e.Timestamp });
        });

        // SeedHistory configuration
        builder.Entity<SeedHistoryDB>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SeedName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.SeededBy).IsRequired().HasMaxLength(100);
            entity.Property(e => e.ErrorMessage).HasMaxLength(1000);

            entity.HasIndex(e => e.SeedName);
            entity.HasIndex(e => new { e.SeedName, e.Success });
        });
    }
}