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
    /// Resolves the download URL for a file. Uses signed URL generation when the file
    /// is stored by the current cloud provider and has a CloudPublicId. Falls back to
    /// the stored FileUrl for legacy files or cross-provider scenarios.
    /// </summary>
    Task<string> ResolveDownloadUrlAsync(string? cloudPublicId, string? storageProvider, string fileUrl);

    /// <summary>
    /// Generates a time-limited signed upload URL for client-direct upload.
    /// Not all providers support this (Cloudinary uses SDK upload instead).
    /// </summary>
    Task<SignedUploadUrl> GenerateUploadUrlAsync(string objectPath, string contentType, int? expiryInMinutes = null);

    /// <summary>
    /// Downloads a file from cloud storage by its cloud public ID.
    /// Used by the download proxy to stream files through the API.
    /// </summary>
    Task<FileDownloadResult> DownloadFileAsync(string cloudPublicId);

    FileType DetermineFileType(string fileName);
    bool ValidateFile(string fileName, long fileSizeInBytes, out string errorMessage);

    string BuildBookkeepingProofPath(Guid userId, int taxYear, Guid taxFilingCaseId, Guid bookkeepingId);
    string BuildBankStatementPath(Guid userId, int taxYear, Guid taxFilingCaseId);
}

public class FileDownloadResult
{
    public Stream Content { get; set; } = Stream.Null;
    public string ContentType { get; set; } = "application/octet-stream";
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
