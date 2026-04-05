using Domain.Enums;

namespace Application.Interfaces;

public interface ICloudStorageService
{
    string ProviderName { get; }
    Task<CloudUploadResult> UploadFileAsync(Stream fileStream, string fileName, string folderPath);
    Task<bool> DeleteFileAsync(string cloudPublicId);

    /// <summary>
    /// Generates a time-limited signed download URL for a private file.
    /// The caller must verify authorization before calling this method.
    /// </summary>
    Task<string> GenerateDownloadUrlAsync(string cloudPublicId, int? expiryInMinutes = null);

    /// <summary>
    /// Generates a time-limited signed upload URL for client-direct upload.
    /// Not all providers support this (Cloudinary uses SDK upload instead).
    /// </summary>
    Task<SignedUploadUrl> GenerateUploadUrlAsync(string objectPath, string contentType, int? expiryInMinutes = null);

    FileType DetermineFileType(string fileName);
    bool ValidateFile(string fileName, long fileSizeInBytes, out string errorMessage);

    string BuildBookkeepingProofPath(Guid userId, int taxYear, Guid taxFilingCaseId, Guid bookkeepingId);
    string BuildBankStatementPath(Guid userId, int taxYear, Guid taxFilingCaseId);
}

public class CloudUploadResult
{
    public bool Success { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public string PublicId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSizeInBytes { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
}

public class SignedUploadUrl
{
    public string Url { get; set; } = string.Empty;
    public string ObjectPath { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
