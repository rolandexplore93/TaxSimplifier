using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class ReferralWithdrawalConfiguration : IEntityTypeConfiguration<ReferralWithdrawal>
{
    public void Configure(EntityTypeBuilder<ReferralWithdrawal> builder)
    {
        builder.ToTable("ReferralWithdrawals", t =>
        {
            t.HasCheckConstraint(
                "CK_ReferralWithdrawals_Amount_Positive",
                "Amount > 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.BankAccountId)
            .IsRequired();

        builder.Property(x => x.Amount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.RequestedAt)
            .IsRequired();

        builder.Property(x => x.ProcessedAt)
            .IsRequired(false);

        builder.Property(x => x.AdminNotes)
            .HasMaxLength(500);

        builder.Property(x => x.ReferenceNumber)
            .HasMaxLength(50);

        // Indexes
        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_ReferralWithdrawals_UserId");

        builder.HasIndex(x => x.BankAccountId)
            .HasDatabaseName("IX_ReferralWithdrawals_BankAccountId");

        builder.HasIndex(x => x.Status)
            .HasDatabaseName("IX_ReferralWithdrawals_Status");

        builder.HasIndex(x => x.RequestedAt)
            .HasDatabaseName("IX_ReferralWithdrawals_RequestedAt");

        builder.HasIndex(x => new { x.UserId, x.RequestedAt })
            .HasDatabaseName("IX_ReferralWithdrawals_UserId_RequestedAt");

        builder.HasIndex(x => x.ReferenceNumber)
            .HasDatabaseName("IX_ReferralWithdrawals_ReferenceNumber")
            .HasFilter("[ReferenceNumber] IS NOT NULL");

        // Relationships
        builder.HasOne<ApplicationIdentityUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.BankAccount)
            .WithMany(x => x.ReferralWithdrawals)
            .HasForeignKey(x => x.BankAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        // Ignore navigation properties
        builder.Ignore(x => x.User);
    }
}
