using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Domain.Enums;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services.CloudStorage.Common;

/// <summary>
/// Base class for cloud storage providers. Implements shared logic for
/// file validation, path building, file type detection, and content type mapping.
/// </summary>
public abstract class CloudStorageServiceBase : ICloudStorageService
{
    private static readonly HttpClient s_httpClient = new();

    protected readonly CloudStorageSettings Settings;
    protected readonly ILoggerManager Logger;

    protected CloudStorageServiceBase(
        IOptions<CloudStorageSettings> settings,
        ILoggerManager logger)
    {
        Settings = settings.Value;
        Logger = logger;
    }

    public string ProviderName => Settings.Provider;

    // Provider-specific (each subclass must implement)
    public abstract Task<CloudUploadResult> UploadFileAsync(Stream fileStream, string fileName, string folderPath);
    public abstract Task<bool> DeleteFileAsync(string cloudPublicId);
    public abstract Task<string> GenerateDownloadUrlAsync(string cloudPublicId, int? expiryInMinutes = null);
    public abstract Task<SignedUploadUrl> GenerateUploadUrlAsync(string objectPath, string contentType, int? expiryInMinutes = null);

    /// <summary>
    /// Downloads a file from cloud storage. Default implementation uses a signed URL
    /// with HTTP GET (suitable for Cloudinary). GCS overrides with native SDK call.
    /// </summary>
    public virtual async Task<FileDownloadResult> DownloadFileAsync(string cloudPublicId)
    {
        var signedUrl = await GenerateDownloadUrlAsync(cloudPublicId);
        if (string.IsNullOrEmpty(signedUrl))
            throw new InvalidOperationException($"Could not generate download URL for {cloudPublicId}");

        var response = await s_httpClient.GetAsync(signedUrl);
        response.EnsureSuccessStatusCode();

        var stream = new MemoryStream();
        await response.Content.CopyToAsync(stream);
        stream.Position = 0;

        var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";

        return new FileDownloadResult
        {
            Content = stream,
            ContentType = contentType
        };
    }

    // Shared implementations
    public async Task<string> ResolveDownloadUrlAsync(string? cloudPublicId, string? storageProvider, string fileUrl)
    {
        if (!string.IsNullOrEmpty(cloudPublicId) &&
            string.Equals(storageProvider, ProviderName, StringComparison.OrdinalIgnoreCase))
        {
            var signedUrl = await GenerateDownloadUrlAsync(cloudPublicId);
            if (!string.IsNullOrEmpty(signedUrl))
                return signedUrl;
        }

        return fileUrl;
    }

    public string BuildBookkeepingProofPath(Guid userId, int taxYear, Guid taxFilingCaseId, Guid bookkeepingId)
    {
        return $"{Settings.Folder}/{userId}/{taxYear}-{taxFilingCaseId}/bk-{bookkeepingId}";
    }

    public string BuildBankStatementPath(Guid userId, int taxYear, Guid taxFilingCaseId)
    {
        return $"{Settings.Folder}/{userId}/{taxYear}-{taxFilingCaseId}/bs";
    }

    public FileType DetermineFileType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        return extension switch
        {
            ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".webp" => FileType.Image,
            ".pdf" => FileType.PDF,
            ".xlsx" or ".xls" => FileType.Excel,
            ".docx" or ".doc" => FileType.Word,
            ".csv" => FileType.CSV,
            _ => FileType.Other
        };
    }

    public bool ValidateFile(string fileName, long fileSizeInBytes, out string errorMessage)
    {
        errorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(fileName))
        {
            errorMessage = "File name is required";
            return false;
        }

        if (fileSizeInBytes == 0)
        {
            errorMessage = "File is empty";
            return false;
        }

        if (fileSizeInBytes > Settings.MaxFileSizeInBytes)
        {
            var maxSizeMB = Settings.MaxFileSizeInBytes / 1024 / 1024;
            errorMessage = $"File size must not exceed {maxSizeMB}MB";
            return false;
        }

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!Settings.AllowedFileTypes.Contains(extension))
        {
            errorMessage = $"File type '{extension}' is not allowed. Allowed types: {string.Join(", ", Settings.AllowedFileTypes)}";
            return false;
        }

        return true;
    }

    protected static string GetContentType(string extension)
    {
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            ".webp" => "image/webp",
            ".tiff" => "image/tiff",
            ".svg" => "image/svg+xml",
            ".pdf" => "application/pdf",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".xls" => "application/vnd.ms-excel",
            ".csv" => "text/csv",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".doc" => "application/msword",
            _ => "application/octet-stream"
        };
    }
}
