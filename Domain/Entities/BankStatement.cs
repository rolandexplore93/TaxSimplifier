using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Bank statement uploaded by user for reconciliation purposes
/// </summary>
public class BankStatement : BaseEntity<Guid>
{
    public Guid Id { get; set; }

    /// <summary>
    /// User who owns this bank statement
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Tax filing case this statement belongs to
    /// </summary>
    public Guid TaxFilingCaseId { get; set; }

    /// <summary>
    /// Month of the statement (1-12)
    /// </summary>
    public int Month { get; set; }

    /// <summary>
    /// Year of the statement
    /// </summary>
    public int Year { get; set; }

    /// <summary>
    /// Bank name
    /// </summary>
    public string BankName { get; set; }

    /// <summary>
    /// Account number (last 4 digits for security)
    /// </summary>
    public string? AccountNumberLast4 { get; set; }

    /// <summary>
    /// URL of the file in cloud storage
    /// </summary>
    public string FileUrl { get; set; }

    /// <summary>
    /// File type (usually PDF or Image)
    /// </summary>
    public FileType FileType { get; set; }

    /// <summary>
    /// Original file name
    /// </summary>
    public string OriginalFileName { get; set; }

    /// <summary>
    /// File size in bytes
    /// </summary>
    public long FileSizeInBytes { get; set; }

    /// <summary>
    /// Cloud storage provider public ID
    /// </summary>
    public string? CloudinaryPublicId { get; set; }

    /// <summary>
    /// Storage provider name
    /// </summary>
    public string StorageProvider { get; set; } = "Cloudinary";

    /// <summary>
    /// Whether the file has been soft deleted
    /// </summary>
    public bool IsFileDeleted { get; set; }

    /// <summary>
    /// Whether this statement has been reconciled by tax expert
    /// </summary>
    public bool? IsReconciled { get; set; }

    /// <summary>
    /// Tax expert who reconciled this statement
    /// </summary>
    public Guid? ReconciledBy { get; set; }

    /// <summary>
    /// When reconciliation was completed
    /// </summary>
    public DateTime? ReconciledAt { get; set; }

    /// <summary>
    /// Notes from tax expert during reconciliation
    /// </summary>
    public string? ReconciliationNotes { get; set; }

    /// <summary>
    /// When the statement was uploaded
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// User who uploaded the statement
    /// </summary>
    public Guid UploadedByUserId { get; set; }

    /// <summary>
    /// Navigation property to User
    /// </summary>
    public virtual User? User { get; set; }

    /// <summary>
    /// Navigation property to TaxFilingCase
    /// </summary>
    public virtual TaxFilingCase? TaxFilingCase { get; set; }

    /// <summary>
    /// Navigation property to user who uploaded
    /// </summary>
    public virtual User? UploadedByUser { get; set; }

    /// <summary>
    /// Navigation property to tax expert who reconciled
    /// </summary>
    public virtual User? ReconcilerExpert { get; set; }
}
