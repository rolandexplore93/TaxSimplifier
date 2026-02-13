namespace Application.Settings;

public class CloudStorageSettings
{
    public string Provider { get; set; } = "Cloudinary";
    public string CloudName { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ApiSecret { get; set; } = string.Empty;
    public string Folder { get; set; } = "fmt";
    public long MaxFileSizeInBytes { get; set; } = 5242880; // 5MB default
    public string[] AllowedFileTypes { get; set; } = new[] { ".jpg", ".jpeg", ".png", ".pdf", ".xlsx", ".xls", ".csv", ".docx", ".doc" };
}
