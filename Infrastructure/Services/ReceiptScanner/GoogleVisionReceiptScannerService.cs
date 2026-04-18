using Application.DTOs.TaxReturn;
using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services.ReceiptScanner;

public class GoogleVisionReceiptScannerService : IReceiptScannerService
{
    private readonly GoogleVisionSettings _settings;

    public GoogleVisionReceiptScannerService(IOptions<ReceiptScannerSettings> settings)
    {
        _settings = settings.Value.GoogleVision
            ?? throw new InvalidOperationException("Google Vision settings are not configured.");
    }

    public Task<ScannedReceiptResult> ScanReceiptAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default)
    {
        // Soon to be decided
        throw new NotImplementedException();
    }
}
