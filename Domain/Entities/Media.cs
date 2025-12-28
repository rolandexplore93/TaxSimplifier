using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Media file (receipt, invoice, document) uploaded by user
/// </summary>
public class Media : BaseEntity<Guid>
{
    public Guid Id { get; set; }

    /// <summary>
    /// URL of the file in cloud storage (Cloudinary, AWS S3)
    /// </summary>
    public string FileUrl { get; set; }

    /// <summary>
    /// Type of file (Image, PDF, Excel)
    /// </summary>
    public FileType FileType { get; set; }

    /// <summary>
    /// Bookkeeping record this file belongs to
    /// </summary>
    public Guid BookkeepingId { get; set; }

    /// <summary>
    /// Whether the file has been soft deleted
    /// </summary>
    public bool IsFileDeleted { get; set; }

    /// <summary>
    /// When the file was uploaded
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// User who uploaded the file
    /// </summary>
    public Guid UploadedByUserId { get; set; }

    /// <summary>
    /// Original file name
    /// </summary>
    public string? OriginalFileName { get; set; }

    /// <summary>
    /// File size in bytes
    /// </summary>
    public long? FileSizeInBytes { get; set; }

    /// <summary>
    /// Cloud storage provider (Cloudinary, AWS S3, Azure Blob)
    /// </summary>
    public string? StorageProvider { get; set; }

    /// <summary>
    /// Public ID from cloud storage provider
    /// </summary>
    public string? CloudinaryPublicId { get; set; }

    /// <summary>
    /// Navigation property to Bookkeeping
    /// </summary>
    public virtual Bookkeeping? Bookkeeping { get; set; }

    /// <summary>
    /// Navigation property to User who uploaded
    /// </summary>
    public virtual User? UploadedByUser { get; set; }
}
