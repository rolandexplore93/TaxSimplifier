using Domain.Enums;

namespace Application.Interfaces;

public interface ICloudStorageService
{
    Task<CloudUploadResult> UploadFileAsync(Stream fileStream, string fileName, string folder, Guid userId);
    Task<bool> DeleteFileAsync(string publicId);
    Task<string> GetFileUrlAsync(string publicId);
    FileType DetermineFileType(string fileName);
    bool ValidateFile(string fileName, long fileSizeInBytes, out string errorMessage);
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
