namespace Application.Settings;

public class CloudStorageSettings
{
    /// <summary>
    /// Supported providers: "Cloudinary", "GoogleCloudStorage"
    /// </summary>
    public string Provider { get; set; } = "GoogleCloudStorage";

    // Shared
    public string Folder { get; set; } = "fmt";
    public long MaxFileSizeInBytes { get; set; } = 5242880; // 5MB default
    public string[] AllowedFileTypes { get; set; } = [".jpg", ".jpeg", ".png", ".pdf", ".xlsx", ".xls", ".csv", ".docx", ".doc"];
    public int SignedUrlExpiryMinutes { get; set; } = 15;

    /// <summary>
    /// Base64-encoded 32-byte AES-256 key for application-level file encryption.
    /// When set, files are encrypted before upload and decrypted on download.
    /// Generate with: Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
    /// </summary>
    public string? FileEncryptionKey { get; set; }

    // Provider-specific
    public CloudinaryProviderSettings Cloudinary { get; set; } = new();
    public GcsProviderSettings GoogleCloudStorage { get; set; } = new();
}

public class CloudinaryProviderSettings
{
    public string CloudName { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ApiSecret { get; set; } = string.Empty;
}

public class GcsProviderSettings
{
    public string BucketName { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;

    /// <summary>
    /// Path to service account JSON key file. Required for signed URL generation.
    /// If empty, falls back to Application Default Credentials (GOOGLE_APPLICATION_CREDENTIALS env var).
    /// </summary>
    public string CredentialFilePath { get; set; } = string.Empty;
}
