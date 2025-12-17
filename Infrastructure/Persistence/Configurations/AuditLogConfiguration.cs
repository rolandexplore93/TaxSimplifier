using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for AuditLog entity
/// Maps directly to "AuditLogs" table (no separate AuditLogDB model)
/// </summary>
public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Timestamp)
        .IsRequired();

        builder.Property(a => a.ActionTag)
        .IsRequired()
        .HasMaxLength(100);

        builder.Property(a => a.UserEmail)
        .HasMaxLength(100);

        builder.Property(a => a.IpAddress)
       .HasMaxLength(50);

        builder.Property(a => a.UserAgent)
        .HasMaxLength(500);

        builder.Property(a => a.RequestObject)
        .HasMaxLength(4000);

        builder.Property(a => a.Severity)
        .IsRequired()
        .HasConversion<string>() // Store enum as string
        .HasMaxLength(20);

        // Note: UserRoles is a List<string> - EF Core will handle this automatically
        // It will be serialized as JSON in the database

        // Indexes for common queries
        builder.HasIndex(a => a.Timestamp)
        .HasDatabaseName("IX_AuditLogs_Timestamp");

        builder.HasIndex(a => a.UserId)
          .HasDatabaseName("IX_AuditLogs_UserId");

        builder.HasIndex(a => a.ActionTag)
        .HasDatabaseName("IX_AuditLogs_ActionTag");

        builder.HasIndex(a => new { a.UserId, a.Timestamp })
        .HasDatabaseName("IX_AuditLogs_UserId_Timestamp");

        builder.HasIndex(a => new { a.UserEmail, a.Timestamp })
        .HasDatabaseName("IX_AuditLogs_UserEmail_Timestamp");
    }
}
