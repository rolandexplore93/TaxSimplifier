using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Infrastructure.Services.CloudStorage.Common;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services.CloudStorage;

public class CloudinaryService : CloudStorageServiceBase
{
    private readonly Cloudinary _cloudinary;

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tiff", ".svg"
    };

    public CloudinaryService(
        IOptions<CloudStorageSettings> settings,
        ILoggerManager logger)
        : base(settings, logger)
    {
        var account = new Account(
            Settings.Cloudinary.CloudName,
            Settings.Cloudinary.ApiKey,
            Settings.Cloudinary.ApiSecret);

        _cloudinary = new Cloudinary(account);
        _cloudinary.Api.Secure = true;
    }

    public override async Task<CloudUploadResult> UploadFileAsync(Stream fileStream, string fileName, string folderPath)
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
            Logger.LogError("Error uploading file to Cloudinary: {FileName}", ex, fileName);
            return new CloudUploadResult
            {
                Success = false,
                ErrorMessage = "An error occurred while uploading the file"
            };
        }
    }

    public override async Task<bool> DeleteFileAsync(string publicId)
    {
        try
        {
            // Try authenticated image deletion first
            var deleteParams = new DeletionParams(publicId)
            {
                ResourceType = ResourceType.Image,
                Type = "authenticated"
            };
            var result = await _cloudinary.DestroyAsync(deleteParams);

            if (result.Result == "ok")
            {
                Logger.LogInfo("File deleted from Cloudinary: {PublicId}", publicId);
                return true;
            }

            // Retry as authenticated raw (PDFs, Excel, etc.)
            deleteParams = new DeletionParams(publicId)
            {
                ResourceType = ResourceType.Raw,
                Type = "authenticated"
            };
            result = await _cloudinary.DestroyAsync(deleteParams);

            if (result.Result == "ok")
            {
                Logger.LogInfo("Raw file deleted from Cloudinary: {PublicId}", publicId);
                return true;
            }

            // Fallback: try default (public) deletion for legacy files uploaded before authenticated change
            deleteParams = new DeletionParams(publicId);
            result = await _cloudinary.DestroyAsync(deleteParams);

            if (result.Result == "ok")
            {
                Logger.LogInfo("Legacy file deleted from Cloudinary: {PublicId}", publicId);
                return true;
            }

            Logger.LogWarning("Cloudinary deletion failed: {PublicId}, Result: {Result}", publicId, result.Result);
            return false;
        }
        catch (Exception ex)
        {
            Logger.LogError("Error deleting file from Cloudinary: {PublicId}", ex, publicId);
            return false;
        }
    }

    public override Task<string> GenerateDownloadUrlAsync(string publicId, int? expiryInMinutes = null)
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
            Logger.LogError("Error getting file URL from Cloudinary: {PublicId}", ex, publicId);
            return Task.FromResult(string.Empty);
        }
    }

    public override Task<SignedUploadUrl> GenerateUploadUrlAsync(string objectPath, string contentType, int? expiryInMinutes = null)
    {
        throw new NotSupportedException("Cloudinary does not support signed upload URLs. Use UploadFileAsync for backend upload.");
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
            Logger.LogInfo("Image uploaded to Cloudinary: {PublicId}", uploadResult.PublicId);

            return new CloudUploadResult
            {
                Success = true,
                FileUrl = uploadResult.SecureUrl.ToString(),
                PublicId = uploadResult.PublicId,
                FileName = fileName,
                FileSizeInBytes = fileStream.Length
            };
        }

        Logger.LogWarning("Cloudinary image upload failed: {Error}", uploadResult.Error?.Message);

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
            Logger.LogInfo("Raw file uploaded to Cloudinary: {PublicId}", uploadResult.PublicId);

            return new CloudUploadResult
            {
                Success = true,
                FileUrl = uploadResult.SecureUrl.ToString(),
                PublicId = uploadResult.PublicId,
                FileName = fileName,
                FileSizeInBytes = fileStream.Length
            };
        }

        Logger.LogWarning("Cloudinary raw file upload failed: {Error}", uploadResult.Error?.Message);

        return new CloudUploadResult
        {
            Success = false,
            ErrorMessage = uploadResult.Error?.Message ?? "File upload failed"
        };
    }

    private static bool IsImageFile(string extension)
    {
        return ImageExtensions.Contains(extension);
    }
}
