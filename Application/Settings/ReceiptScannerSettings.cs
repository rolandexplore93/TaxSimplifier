namespace Application.Settings;

public class ReceiptScannerSettings
{
    public string Provider { get; set; } = "OpenAI";
    public OpenAIVisionSettings? OpenAI { get; set; }
    public GoogleVisionSettings? GoogleVision { get; set; }
    public ImagePreprocessingSettings Preprocessing { get; set; } = new();
}

public class OpenAIVisionSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gpt-4.1-mini";
    public string Detail { get; set; } = "high";
    public int MaxRetries { get; set; } = 0;
    public int TimeoutSeconds { get; set; } = 60;
}

public class GoogleVisionSettings
{
    public string ApiKey { get; set; } = string.Empty;
}

public class ImagePreprocessingSettings
{
    public int MaxWidth { get; set; } = 1024;
    public int JpegQuality { get; set; } = 85;
}
