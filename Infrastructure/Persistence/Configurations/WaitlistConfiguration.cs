using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for Waitlist entity
/// Maps directly to "Waitlists" table (no separate WaitlistDB model)
/// </summary>
public class WaitlistConfiguration : IEntityTypeConfiguration<Waitlist>
{
    public void Configure(EntityTypeBuilder<Waitlist> builder)
    {
        builder.ToTable("Waitlists");

        builder.HasKey(w => w.Id);

        builder.Property(w => w.Email)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(w => w.IPAddress)
            .HasMaxLength(50);

        builder.Property(w => w.CreatedOn)
            .IsRequired();

        // Indexes
        builder.HasIndex(w => w.Email)
            .HasDatabaseName("IX_Waitlists_Email");

        builder.HasIndex(w => w.CreatedOn)
            .HasDatabaseName("IX_Waitlists_CreatedOn");
    }
}
