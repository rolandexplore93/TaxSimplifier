using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class ServiceIntentConfiguration : IEntityTypeConfiguration<ServiceIntent>
{
    public void Configure(EntityTypeBuilder<ServiceIntent> builder)
    {
        builder.ToTable("ServiceIntents");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.ServiceType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.SelectedPackage)
            .IsRequired();

        builder.Property(x => x.PlanType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.ExpiresAt)
            .IsRequired(false);

        builder.Property(x => x.ConvertedAt)
            .IsRequired(false);

        builder.Property(x => x.SubscriptionId)
            .IsRequired(false);

        builder.Property(x => x.BusinessName)
            .IsRequired(false)
            .HasMaxLength(200);

        // Indexes
        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_ServiceIntents_UserId");

        builder.HasIndex(x => x.Status)
            .HasDatabaseName("IX_ServiceIntents_Status");

        builder.HasIndex(x => x.ServiceType)
            .HasDatabaseName("IX_ServiceIntents_ServiceType");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("IX_ServiceIntents_CreatedAt");

        builder.HasIndex(x => x.ExpiresAt)
           .HasDatabaseName("IX_ServiceIntents_ExpiresAt")
           .HasFilter("[ExpiresAt] IS NOT NULL");

        // Composite index for common queries
        builder.HasIndex(x => new { x.UserId, x.Status })
          .HasDatabaseName("IX_ServiceIntents_UserId_Status");

        // Ignore navigation properties
        builder.Ignore(x => x.User);
    }
}
