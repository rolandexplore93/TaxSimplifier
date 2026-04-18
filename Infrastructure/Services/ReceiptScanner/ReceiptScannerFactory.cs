using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services.ReceiptScanner;

public class ReceiptScannerFactory : IReceiptScannerFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ReceiptScannerSettings _settings;

    public ReceiptScannerFactory(IServiceProvider serviceProvider, IOptions<ReceiptScannerSettings> settings)
    {
        _serviceProvider = serviceProvider;
        _settings = settings.Value;
    }

    public IReceiptScannerService GetScanner()
    {
        return _settings.Provider switch
        {
            "OpenAI" => _serviceProvider.GetService(typeof(OpenAIReceiptScannerService)) as IReceiptScannerService
                ?? throw new InvalidOperationException("OpenAI receipt scanner service not registered."),
            "GoogleVision" => _serviceProvider.GetService(typeof(GoogleVisionReceiptScannerService)) as IReceiptScannerService
                ?? throw new InvalidOperationException("Google Vision receipt scanner service not registered."),
            _ => throw new NotSupportedException($"Receipt scanner provider '{_settings.Provider}' is not supported.")
        };
    }
}
