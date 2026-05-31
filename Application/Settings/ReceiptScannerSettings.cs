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
    public string Model { get; set; } = "gpt-4o";
    public string Detail { get; set; } = "high";
    public int MaxRetries { get; set; } = 0;
    public int TimeoutSeconds { get; set; } = 60;
    public int MaxTokens { get; set; } = 4096;
}

public class GoogleVisionSettings
{
    public string ApiKey { get; set; } = string.Empty;
}

public class ImagePreprocessingSettings
{
    /// <summary>Maximum width in pixels. Receipts are portrait so width is the binding constraint.</summary>
    public int MaxWidth { get; set; } = 2048;

    /// <summary>
    /// Maximum tile height in pixels. Receipts taller than this after resizing are split into
    /// overlapping tiles so the vision model can read every line item clearly.
    /// </summary>
    public int MaxTileHeight { get; set; } = 3000;

    /// <summary>Pixel overlap between consecutive tiles to avoid cutting across text lines.</summary>
    public int TileOverlap { get; set; } = 200;

    /// <summary>
    /// Apply OCR-oriented enhancements (grayscale, contrast boost, sharpening).
    /// Recommended for receipts and printed documents.
    /// </summary>
    public bool EnableOcrEnhancements { get; set; } = true;
}
