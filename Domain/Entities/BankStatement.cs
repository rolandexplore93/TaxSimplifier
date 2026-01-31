using Domain.Enums;

namespace Domain.Entities;

public class BankStatement : BaseEntity<Guid>
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid TaxFilingCaseId { get; set; }
    public string Month { get; set; }
    public int Year { get; set; }
    public string BankName { get; set; }
    public string? AccountNumber { get; set; }
    public string FileUrl { get; set; }
    public FileType FileType { get; set; }
    public string FileName { get; set; }
    public string? CloudinaryPublicId { get; set; }
    public string StorageProvider { get; set; } = "Cloudinary";
    public bool? IsReconciled { get; set; }
    public Guid? ReconciledBy { get; set; }
    public DateTime? ReconciledAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Guid UploadedByUserId { get; set; }

    /// <summary>
    /// Navigation properties
    /// </summary>
    public virtual User? User { get; set; }
    public virtual TaxFilingCase? TaxFilingCase { get; set; }
    public virtual User? UploadedByUser { get; set; }
    public virtual User? ReconcilerExpert { get; set; }
}
