using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class MediaConfiguration : IEntityTypeConfiguration<Media>
{
    public void Configure(EntityTypeBuilder<Media> builder)
    {
        builder.ToTable("Media");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FileUrl)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.FileType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.BookkeepingId)
            .IsRequired();

        builder.Property(x => x.IsFileDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UploadedByUserId)
            .IsRequired();

        builder.Property(x => x.OriginalFileName)
            .HasMaxLength(255);

        builder.Property(x => x.FileSizeInBytes)
            .IsRequired(false);

        builder.Property(x => x.StorageProvider)
            .HasMaxLength(50);

        builder.Property(x => x.CloudinaryPublicId)
            .HasMaxLength(200);

        // Indexes
        builder.HasIndex(x => x.BookkeepingId)
            .HasDatabaseName("IX_Media_BookkeepingId");

        builder.HasIndex(x => x.UploadedByUserId)
            .HasDatabaseName("IX_Media_UploadedByUserId");

        builder.HasIndex(x => x.IsFileDeleted)
            .HasDatabaseName("IX_Media_IsFileDeleted");

        builder.HasIndex(x => x.CreatedAt)
           .HasDatabaseName("IX_Media_CreatedAt");

        // Composite indexes
        builder.HasIndex(x => new { x.BookkeepingId, x.IsFileDeleted })
            .HasDatabaseName("IX_Media_BookkeepingId_IsFileDeleted");

        // Ignore navigation properties
        builder.Ignore(x => x.Bookkeeping);
        builder.Ignore(x => x.UploadedByUser);
    }
}
