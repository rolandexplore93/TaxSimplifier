using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Storage.V1;
using Infrastructure.Services.CloudStorage.Common;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services.CloudStorage;

public class GoogleCloudStorageService : CloudStorageServiceBase
{
    private readonly StorageClient _storageClient;
    private readonly UrlSigner _urlSigner;

    public GoogleCloudStorageService(
        IOptions<CloudStorageSettings> settings,
        ILoggerManager logger)
        : base(settings, logger)
    {
        ServiceAccountCredential serviceAccountCredential;
        GoogleCredential googleCredential;

        if (!string.IsNullOrEmpty(Settings.GoogleCloudStorage.CredentialFilePath))
        {
            serviceAccountCredential = CredentialFactory.FromFile<ServiceAccountCredential>(Settings.GoogleCloudStorage.CredentialFilePath);
            googleCredential = serviceAccountCredential.ToGoogleCredential();
        }
        else
        {
            googleCredential = GoogleCredential.GetApplicationDefault();
            serviceAccountCredential = googleCredential.UnderlyingCredential as ServiceAccountCredential
                ?? throw new InvalidOperationException(
                    "GCS signed URL generation requires a service account credential. " +
                    "Set 'CredentialFilePath' to a service account JSON key file path in CloudStorageSettings, " +
                    "or set the GOOGLE_APPLICATION_CREDENTIALS environment variable to a service account key file.");
        }

        _storageClient = StorageClient.Create(googleCredential);

        // Signed URLs require a service account credential for V4 signing.
        // For GKE/Cloud Run with Workload Identity, use IAM-based signing via UrlSigner.FromBlobSigner instead.
        _urlSigner = UrlSigner.FromCredential(serviceAccountCredential);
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
            var uniqueId = Guid.NewGuid().ToString("N")[..12];
            var objectName = $"{folderPath}/{uniqueId}{extension}";
            var contentType = GetContentType(extension);

            if (fileStream.CanSeek)
            {
                fileStream.Position = 0;
            }

            await _storageClient.UploadObjectAsync(
                Settings.GoogleCloudStorage.BucketName,
                objectName,
                contentType,
                fileStream);

            Logger.LogInfo("File uploaded to GCS: {ObjectName} in bucket {Bucket}", objectName, Settings.GoogleCloudStorage.BucketName);

            return new CloudUploadResult
            {
                Success = true,
                FileUrl = string.Empty, // Private bucket — no public URL
                PublicId = objectName,
                FileName = fileName,
                FileSizeInBytes = fileStream.Length
            };
        }
        catch (Google.GoogleApiException ex)
        {
            Logger.LogError("GCS upload failed for {FileName}: {StatusCode}", ex, fileName, ex.HttpStatusCode);
            return new CloudUploadResult
            {
                Success = false,
                ErrorMessage = "An error occurred while uploading the file"
            };
        }
        catch (Exception ex)
        {
            Logger.LogError("Unexpected error uploading to GCS: {FileName}", ex, fileName);
            return new CloudUploadResult
            {
                Success = false,
                ErrorMessage = "An error occurred while uploading the file"
            };
        }
    }

    public override async Task<bool> DeleteFileAsync(string objectName)
    {
        try
        {
            await _storageClient.DeleteObjectAsync(Settings.GoogleCloudStorage.BucketName, objectName);
            Logger.LogInfo("File deleted from GCS: {ObjectName}", objectName);
            return true;
        }
        catch (Google.GoogleApiException ex) when (ex.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
        {
            Logger.LogWarning("GCS file not found for deletion (already removed): {ObjectName}", objectName);
            return true;
        }
        catch (Exception ex)
        {
            Logger.LogError("Error deleting file from GCS: {ObjectName}", ex, objectName);
            return false;
        }
    }

    public override async Task<FileDownloadResult> DownloadFileAsync(string cloudPublicId)
    {
        try
        {
            var stream = new MemoryStream();
            await _storageClient.DownloadObjectAsync(
                Settings.GoogleCloudStorage.BucketName,
                cloudPublicId,
                stream);
            stream.Position = 0;

            var extension = Path.GetExtension(cloudPublicId).ToLowerInvariant();
            var contentType = GetContentType(extension);

            return new FileDownloadResult
            {
                Content = stream,
                ContentType = contentType
            };
        }
        catch (Exception ex)
        {
            Logger.LogError("Error downloading file from GCS: {ObjectName}", ex, cloudPublicId);
            throw;
        }
    }

    public override async Task<string> GenerateDownloadUrlAsync(string objectName, int? expiryInMinutes = null)
    {
        try
        {
            var expiry = TimeSpan.FromMinutes(expiryInMinutes ?? Settings.SignedUrlExpiryMinutes);

            var url = await _urlSigner.SignAsync(
                Settings.GoogleCloudStorage.BucketName,
                objectName,
                expiry,
                HttpMethod.Get);

            return url;
        }
        catch (Exception ex)
        {
            Logger.LogError("Error generating signed download URL for GCS object: {ObjectName}", ex, objectName);
            return string.Empty;
        }
    }

    public override async Task<SignedUploadUrl> GenerateUploadUrlAsync(string objectPath, string contentType, int? expiryInMinutes = null)
    {
        var expiry = TimeSpan.FromMinutes(expiryInMinutes ?? Settings.SignedUrlExpiryMinutes);

        var template = UrlSigner.RequestTemplate
            .FromBucket(Settings.GoogleCloudStorage.BucketName)
            .WithObjectName(objectPath)
            .WithHttpMethod(HttpMethod.Put)
            .WithContentHeaders(new Dictionary<string, IEnumerable<string>>
            {
                { "Content-Type", new[] { contentType } }
            });

        var options = UrlSigner.Options.FromDuration(expiry);

        var url = await _urlSigner.SignAsync(template, options);

        return new SignedUploadUrl
        {
            Url = url,
            ObjectPath = objectPath,
            ExpiresAt = DateTime.UtcNow.Add(expiry)
        };
    }
}
