using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Domain.Enums;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class CloudinaryService : ICloudStorageService
{
    private readonly Cloudinary _cloudinary;
    private readonly CloudStorageSettings _settings;
    private readonly ILoggerManager _logger;

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tiff", ".svg"
    };

    public string ProviderName => _settings.Provider;

    public CloudinaryService(
        IOptions<CloudStorageSettings> settings,
        ILoggerManager logger)
    {
        _settings = settings.Value;
        _logger = logger;

        var account = new Account(
            _settings.CloudName,
            _settings.ApiKey,
            _settings.ApiSecret);

        _cloudinary = new Cloudinary(account);
        _cloudinary.Api.Secure = true;
    }

    public async Task<CloudUploadResult> UploadFileAsync(Stream fileStream, string fileName, string folderPath)
    {
        try
        {
            if (!ValidateFile(fileName, fileStream.Length, out var errorMessage))
            {
                return new CloudUploadResult
                {
                    Success = false,
                    ErrorMessage = errorMessage
                };
            }

            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            if (IsImageFile(extension))
            {
                return await UploadImageAsync(fileStream, fileName, folderPath);
            }
            else
            {
                return await UploadRawFileAsync(fileStream, fileName, folderPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError("Error uploading file to Cloudinary: {FileName}", ex, fileName);
            return new CloudUploadResult
            {
                Success = false,
                ErrorMessage = "An error occurred while uploading the file"
            };
        }
    }

    public string BuildBookkeepingProofPath(Guid userId, int taxYear, Guid taxFilingCaseId, Guid bookkeepingId)
    {
        return $"{_settings.Folder}/{userId}/{taxYear}-{taxFilingCaseId}/bk-{bookkeepingId}";
    }

    public string BuildBankStatementPath(Guid userId, int taxYear, Guid taxFilingCaseId)
    {
        return $"{_settings.Folder}/{userId}/{taxYear}-{taxFilingCaseId}/bs";
    }

    private async Task<CloudUploadResult> UploadImageAsync(Stream fileStream, string fileName, string folderPath)
    {
        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(fileName, fileStream),
            Folder = folderPath,
            UseFilename = false,
            UniqueFilename = true,
            Overwrite = false,
            Type = "authenticated"
        };

        var uploadResult = await _cloudinary.UploadAsync(uploadParams);

        if (uploadResult.StatusCode == System.Net.HttpStatusCode.OK)
        {
            _logger.LogInfo("Image uploaded to Cloudinary: {PublicId}", uploadResult.PublicId);

            return new CloudUploadResult
            {
                Success = true,
                FileUrl = uploadResult.SecureUrl.ToString(),
                PublicId = uploadResult.PublicId,
                FileName = fileName,
                FileSizeInBytes = fileStream.Length
            };
        }

        _logger.LogWarning("Cloudinary image upload failed: {Error}", uploadResult.Error?.Message);

        return new CloudUploadResult
        {
            Success = false,
            ErrorMessage = uploadResult.Error?.Message ?? "Image upload failed"
        };
    }

    private async Task<CloudUploadResult> UploadRawFileAsync(Stream fileStream, string fileName, string folderPath)
    {
        var uploadParams = new RawUploadParams
        {
            File = new FileDescription(fileName, fileStream),
            Folder = folderPath,
            UseFilename = false,
            UniqueFilename = true,
            Overwrite = false,
            Type = "authenticated"
        };

        var uploadResult = await _cloudinary.UploadAsync(uploadParams);

        if (uploadResult.StatusCode == System.Net.HttpStatusCode.OK)
        {
            _logger.LogInfo("Raw file uploaded to Cloudinary: {PublicId}", uploadResult.PublicId);

            return new CloudUploadResult
            {
                Success = true,
                FileUrl = uploadResult.SecureUrl.ToString(),
                PublicId = uploadResult.PublicId,
                FileName = fileName,
                FileSizeInBytes = fileStream.Length
            };
        }

        _logger.LogWarning("Cloudinary raw file upload failed: {Error}", uploadResult.Error?.Message);

        return new CloudUploadResult
        {
            Success = false,
            ErrorMessage = uploadResult.Error?.Message ?? "File upload failed"
        };
    }

    public async Task<bool> DeleteFileAsync(string publicId)
    {
        try
        {
            // 29/03/26 Try authenticated image deletion first
            var deleteParams = new DeletionParams(publicId)
            {
                ResourceType = ResourceType.Image,
                Type = "authenticated"
            };
            var result = await _cloudinary.DestroyAsync(deleteParams);

            if (result.Result == "ok")
            {
                _logger.LogInfo("File deleted from Cloudinary: {PublicId}", publicId);
                return true;
            }

            // 29/03/26 Retry as authenticated raw (PDFs, Excel, etc.)
            deleteParams = new DeletionParams(publicId)
            {
                ResourceType = ResourceType.Raw,
                Type = "authenticated"
            };
            result = await _cloudinary.DestroyAsync(deleteParams);

            if (result.Result == "ok")
            {
                _logger.LogInfo("Raw file deleted from Cloudinary: {PublicId}", publicId);
                return true;
            }

            // 29/03/26 Fallback: try default (public) deletion for legacy files uploaded before authenticated change
            deleteParams = new DeletionParams(publicId);
            result = await _cloudinary.DestroyAsync(deleteParams);

            if (result.Result == "ok")
            {
                _logger.LogInfo("Legacy file deleted from Cloudinary: {PublicId}", publicId);
                return true;
            }

            _logger.LogWarning("Cloudinary deletion failed: {PublicId}, Result: {Result}", publicId, result.Result);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError("Error deleting file from Cloudinary: {PublicId}", ex, publicId);
            return false;
        }
    }

    public Task<string> GetFileUrlAsync(string publicId)
    {
        try
        {
            // Generate a signed URL for authenticated files
            var url = _cloudinary.Api.UrlImgUp
                .ResourceType("image")
                .Type("authenticated")
                .Secure(true)
                .Signed(true)
                .Transform(new Transformation())
                .BuildUrl(publicId);

            if (!string.IsNullOrEmpty(url))
                return Task.FromResult(url);

            // Fallback: try as raw resource
            url = _cloudinary.Api.UrlImgUp
                .ResourceType("raw")
                .Type("authenticated")
                .Secure(true)
                .Signed(true)
                .BuildUrl(publicId);

            return Task.FromResult(url ?? string.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError("Error getting file URL from Cloudinary: {PublicId}", ex, publicId);
            return Task.FromResult(string.Empty);
        }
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

        if (fileSizeInBytes > _settings.MaxFileSizeInBytes)
        {
            var maxSizeMB = _settings.MaxFileSizeInBytes / 1024 / 1024;
            errorMessage = $"File size must not exceed {maxSizeMB}MB";
            return false;
        }

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!_settings.AllowedFileTypes.Contains(extension))
        {
            errorMessage = $"File type '{extension}' is not allowed. Allowed types: {string.Join(", ", _settings.AllowedFileTypes)}";
            return false;
        }

        return true;
    }

    private static bool IsImageFile(string extension)
    {
        return ImageExtensions.Contains(extension);
    }
}
