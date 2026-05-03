using Domain.Entities;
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

    public DbSet<Waitlist> Waitlists { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<SeedHistoryDB> SeedHistories { get; set; } // Keeping this as DB model
    public DbSet<ReferralCode> ReferralCodes { get; set; }
    public DbSet<ReferralRewardTier> ReferralRewardTiers { get; set; }
    public DbSet<ReferralTracking> ReferralTrackings { get; set; }
    public DbSet<ReferralAccount> ReferralAccounts { get; set; }
    public DbSet<BankAccount> BankAccounts { get; set; }
    public DbSet<ReferralWithdrawal> ReferralWithdrawals { get; set; }
    public DbSet<TaxCategory> TaxCategories { get; set; }
    public DbSet<FMTClass> FMTClasses { get; set; }
    public DbSet<ExchangeRate> ExchangeRates { get; set; }
    public DbSet<BookkeepingItem> BookkeepingItems { get; set; }
    public DbSet<CouponCode> CouponCodes { get; set; }
    public DbSet<TaxFilingProfileData> TaxFilingProfileData { get; set; }
    public DbSet<VATRemittance> VATRemittances { get; set; }
    public DbSet<Parameter> Parameters { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Apply all configurations from assembly
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // SeedHistory configuration (still using DB model)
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