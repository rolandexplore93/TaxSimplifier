using Application.Interfaces;
using Application.Settings;
using Docnet.Core;
using Docnet.Core.Models;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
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
    private static readonly byte[] PngMagic = [0x89, 0x50, 0x4E, 0x47];
    private static readonly byte[] WebpMagic = [0x52, 0x49, 0x46, 0x46]; // RIFF
    private static readonly byte[] PdfMagic = [0x25, 0x50, 0x44, 0x46]; // %PDF

    public ImagePreprocessingService(IOptions<ReceiptScannerSettings> settings)
    {
        _settings = settings.Value.Preprocessing;
    }

    public bool IsSupported(string fileName, Stream fileStream)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileStream == null || !fileStream.CanRead)
            return false;

        var ext = Path.GetExtension(fileName);
        var isPdf = ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase);
        var isImage = SupportedImageExtensions.Contains(ext);

        if (!isPdf && !isImage)
            return false;

        // Validate actual file content matches extension
        return ValidateContentType(fileStream, isPdf);
    }

    public async Task<List<byte[]>> PreprocessAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(fileName);

        if (ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            return await ConvertPdfToImagesAsync(fileStream, cancellationToken);

        var imageBytes = await ProcessImageAsync(fileStream, cancellationToken);
        return [imageBytes];
    }

    private async Task<byte[]> ProcessImageAsync(Stream fileStream, CancellationToken cancellationToken)
    {
        fileStream.Position = 0;

        using var image = await Image.LoadAsync(fileStream, cancellationToken);

        // Auto-rotate based on EXIF orientation then strip EXIF
        image.Mutate(ctx => ctx.AutoOrient());

        // Strip all metadata (EXIF, GPS, etc.)
        image.Metadata.ExifProfile = null;
        image.Metadata.IccProfile = null;
        image.Metadata.IptcProfile = null;
        image.Metadata.XmpProfile = null;

        // Resize if wider than max
        if (image.Width > _settings.MaxWidth)
        {
            var ratio = (double)_settings.MaxWidth / image.Width;
            var newHeight = (int)(image.Height * ratio);
            image.Mutate(ctx => ctx.Resize(_settings.MaxWidth, newHeight));
        }

        // Encode as JPEG
        using var output = new MemoryStream();
        var encoder = new JpegEncoder { Quality = _settings.JpegQuality };
        await image.SaveAsJpegAsync(output, encoder, cancellationToken);
        return output.ToArray();
    }

    private async Task<List<byte[]>> ConvertPdfToImagesAsync(Stream fileStream, CancellationToken cancellationToken)
    {
        // Read PDF into byte array for Docnet
        fileStream.Position = 0;
        using var ms = new MemoryStream();
        await fileStream.CopyToAsync(ms, cancellationToken);
        var pdfBytes = ms.ToArray();

        var results = new List<byte[]>();

        using var docReader = DocLib.Instance.GetDocReader(pdfBytes, new PageDimensions(1024, 1024));
        var pageCount = docReader.GetPageCount();

        for (var i = 0; i < pageCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var pageReader = docReader.GetPageReader(i);
            var rawBytes = pageReader.GetImage();
            var width = pageReader.GetPageWidth();
            var height = pageReader.GetPageHeight();

            // Docnet returns BGRA pixel data — convert to ImageSharp Image then process
            using var image = Image.LoadPixelData<SixLabors.ImageSharp.PixelFormats.Bgra32>(rawBytes, width, height);

            // Strip metadata
            image.Metadata.ExifProfile = null;
            image.Metadata.IccProfile = null;
            image.Metadata.IptcProfile = null;
            image.Metadata.XmpProfile = null;

            // Resize if needed
            if (image.Width > _settings.MaxWidth)
            {
                var ratio = (double)_settings.MaxWidth / image.Width;
                var newHeight2 = (int)(image.Height * ratio);
                image.Mutate(ctx => ctx.Resize(_settings.MaxWidth, newHeight2));
            }

            using var output = new MemoryStream();
            var encoder = new JpegEncoder { Quality = _settings.JpegQuality };
            await image.SaveAsJpegAsync(output, encoder, cancellationToken);
            results.Add(output.ToArray());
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
                   header.StartsWith(PngMagic) ||
                   header.StartsWith(WebpMagic);
        }
        finally
        {
            fileStream.Position = position;
        }
    }
}
