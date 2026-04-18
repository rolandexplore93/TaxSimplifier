using Application.Interfaces;

namespace Application.Interfaces;

public interface IReceiptScannerFactory
{
    IReceiptScannerService GetScanner();
}
