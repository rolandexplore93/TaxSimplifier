using Application.Interfaces;
using Application.Settings;
using Docnet.Core;
using Docnet.Core.Models;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Processing;

namespace Infrastructure.Services.ReceiptScanner;

public class ImagePreprocessingService : IImagePreprocessingService
{
    private readonly ImagePreprocessingSettings _settings;

    private static readonly HashSet<string> SupportedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    // File magic bytes for content-type validation
    private static readonly byte[] JpegMagic = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngMagic  = [0x89, 0x50, 0x4E, 0x47];
    private static readonly byte[] WebpMagic = [0x52, 0x49, 0x46, 0x46]; // RIFF
    private static readonly byte[] PdfMagic  = [0x25, 0x50, 0x44, 0x46]; // %PDF

    public ImagePreprocessingService(IOptions<ReceiptScannerSettings> settings)
    {
        _settings = settings.Value.Preprocessing;
    }

    public bool IsSupported(string fileName, Stream fileStream)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileStream == null || !fileStream.CanRead)
            return false;

        var ext = Path.GetExtension(fileName);
        var isPdf  = ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase);
        var isImage = SupportedImageExtensions.Contains(ext);

        if (!isPdf && !isImage)
            return false;

        return ValidateContentType(fileStream, isPdf);
    }

    public async Task<List<byte[]>> PreprocessAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(fileName);

        if (ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            return await ConvertPdfToImagesAsync(fileStream, cancellationToken);

        return await ProcessImageAsync(fileStream, cancellationToken);
    }

    /// <summary>
    /// Prepares a single receipt image for OCR:
    ///   1. Auto-orient (EXIF rotation fix)
    ///   2. Strip all metadata
    ///   3. Scale down width if over MaxWidth (preserving aspect ratio)
    ///   4. OCR enhancements: grayscale -> contrast boost -> sharpen
    ///   5. Tile vertically if the receipt is taller than MaxTileHeight
    ///   6. Encode each tile as lossless PNG (no compression artefacts on text edges)
    /// </summary>
    private async Task<List<byte[]>> ProcessImageAsync(Stream fileStream, CancellationToken cancellationToken)
    {
        fileStream.Position = 0;

        using var image = await Image.LoadAsync(fileStream, cancellationToken);

        // Step 1 - fix rotation from EXIF data then strip all metadata
        image.Mutate(ctx => ctx.AutoOrient());
        image.Metadata.ExifProfile = null;
        image.Metadata.IccProfile  = null;
        image.Metadata.IptcProfile = null;
        image.Metadata.XmpProfile  = null;

        // Step 2 - scale width down if needed (height scales proportionally)
        if (image.Width > _settings.MaxWidth)
        {
            var ratio = (double)_settings.MaxWidth / image.Width;
            image.Mutate(ctx => ctx.Resize(_settings.MaxWidth, (int)(image.Height * ratio)));
        }

        // Step 3 - OCR-oriented enhancements (grayscale -> contrast -> sharpen)
        // PNG output means these enhancements reach the model without JPEG re-compression artefacts
        if (_settings.EnableOcrEnhancements)
        {
            image.Mutate(ctx => ctx
                .Grayscale()       // remove colour noise; black text on white background
                .Contrast(1.4f));  // boost contrast so faint thermal-print text becomes crisp
        }

        // Step 4 - tile vertically for long receipts so no line items fall outside the model's vision window
        return await TileAndEncodeAsync(image, cancellationToken);
    }

    /// <summary>
    /// Splits a tall image into overlapping vertical tiles and encodes each as lossless PNG.
    /// If the image fits within MaxTileHeight a single tile is returned.
    /// Tiles overlap by TileOverlap pixels to avoid cutting across text lines.
    /// </summary>
    private async Task<List<byte[]>> TileAndEncodeAsync(Image image, CancellationToken cancellationToken)
    {
        var results = new List<byte[]>();
        // BestSpeed keeps file sizes manageable while remaining fully lossless
        var encoder = new PngEncoder { CompressionLevel = PngCompressionLevel.BestSpeed };

        if (image.Height <= _settings.MaxTileHeight)
        {
            using var output = new MemoryStream();
            await image.SaveAsPngAsync(output, encoder, cancellationToken);
            results.Add(output.ToArray());
            return results;
        }

        // Tile the image in vertical strips with overlap so text lines at tile boundaries are not cut
        var step = _settings.MaxTileHeight - _settings.TileOverlap;
        for (var y = 0; y < image.Height; y += step)
        {
            var tileHeight = Math.Min(_settings.MaxTileHeight, image.Height - y);
            var cropRect   = new Rectangle(0, y, image.Width, tileHeight);

            using var tile = image.Clone(ctx => ctx.Crop(cropRect));
            using var output = new MemoryStream();
            await tile.SaveAsPngAsync(output, encoder, cancellationToken);
            results.Add(output.ToArray());
        }

        return results;
    }

    private async Task<List<byte[]>> ConvertPdfToImagesAsync(Stream fileStream, CancellationToken cancellationToken)
    {
        fileStream.Position = 0;
        using var ms = new MemoryStream();
        await fileStream.CopyToAsync(ms, cancellationToken);
        var pdfBytes = ms.ToArray();

        var results = new List<byte[]>();

        using var docReader = DocLib.Instance.GetDocReader(pdfBytes, new PageDimensions(2200, 3000));
        var pageCount = docReader.GetPageCount();

        for (var i = 0; i < pageCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var pageReader = docReader.GetPageReader(i);
            var rawBytes = pageReader.GetImage();
            var width    = pageReader.GetPageWidth();
            var height   = pageReader.GetPageHeight();

            // Docnet returns BGRA pixel data - convert to ImageSharp for processing
            using var image = Image.LoadPixelData<SixLabors.ImageSharp.PixelFormats.Bgra32>(rawBytes, width, height);

            image.Metadata.ExifProfile = null;
            image.Metadata.IccProfile  = null;
            image.Metadata.IptcProfile = null;
            image.Metadata.XmpProfile  = null;

            if (image.Width > _settings.MaxWidth)
            {
                var ratio = (double)_settings.MaxWidth / image.Width;
                image.Mutate(ctx => ctx.Resize(_settings.MaxWidth, (int)(image.Height * ratio)));
            }

            if (_settings.EnableOcrEnhancements)
            {
                image.Mutate(ctx => ctx
                    .Grayscale()
                    .Contrast(1.4f));
            }

            // Each PDF page may itself be a long receipt - tile it too
            var pageTiles = await TileAndEncodeAsync(image, cancellationToken);
            results.AddRange(pageTiles);
        }

        return results;
    }

    private static bool ValidateContentType(Stream fileStream, bool expectPdf)
    {
        var position = fileStream.Position;
        try
        {
            Span<byte> header = stackalloc byte[4];
            fileStream.Position = 0;
            var bytesRead = fileStream.Read(header);
            if (bytesRead < 4)
                return false;

            if (expectPdf)
                return header.StartsWith(PdfMagic);

            return header.StartsWith(JpegMagic) ||
                   header.StartsWith(PngMagic)  ||
                   header.StartsWith(WebpMagic);
        }
        finally
        {
            fileStream.Position = position;
        }
    }
}
