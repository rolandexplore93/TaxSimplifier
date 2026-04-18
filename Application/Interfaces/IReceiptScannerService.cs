using Application.DTOs.TaxReturn;

namespace Application.Interfaces;

public interface IReceiptScannerService
{
    Task<ScannedReceiptResult> ScanReceiptAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default);
}

public interface IImagePreprocessingService
{
    /// <summary>
    /// Validates that the file is a supported image or PDF format by inspecting content bytes.
    /// </summary>
    bool IsSupported(string fileName, Stream fileStream);

    /// <summary>
    /// Preprocesses an image: auto-rotate via EXIF, resize to maxWidth, compress as JPEG, strip metadata.
    /// Returns one or more JPEG byte arrays (multiple for multi-page PDFs).
    /// </summary>
    Task<List<byte[]>> PreprocessAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default);
}

public interface IReceiptValidationService
{
    /// <summary>
    /// Validates the AI-extracted result and returns warnings. Returns empty list if valid.
    /// </summary>
    List<string> Validate(ScannedReceiptResult result);
}
