using Application.DTOs.TaxReturn;
using Application.Interfaces;

namespace Infrastructure.Services.ReceiptScanner;

public class ReceiptValidationService : IReceiptValidationService
{
    public List<string> Validate(ScannedReceiptResult result)
    {
        var warnings = new List<string>();

        if (result.TotalAmount is null or <= 0)
            warnings.Add("Total amount is missing or not positive");

        if (result.VATAmount.HasValue && result.TotalAmount.HasValue && result.VATAmount > result.TotalAmount)
            warnings.Add("VAT amount exceeds total amount");

        if (result.SubtotalAmount.HasValue && result.VATAmount.HasValue && result.TotalAmount.HasValue)
        {
            var expectedTotal = result.SubtotalAmount.Value + result.VATAmount.Value;
            var tolerance = Math.Max(expectedTotal * 0.02m, 0.01m); // 2% tolerance
            if (Math.Abs(expectedTotal - result.TotalAmount.Value) > tolerance)
                warnings.Add($"Subtotal ({result.SubtotalAmount}) + VAT ({result.VATAmount}) does not approximate total ({result.TotalAmount})");
        }

        if (result.TransactionDate.HasValue)
        {
            if (result.TransactionDate.Value > DateTime.UtcNow.AddDays(1))
                warnings.Add("Transaction date is in the future");

            if (result.TransactionDate.Value < new DateTime(2000, 1, 1))
                warnings.Add("Transaction date is unreasonably old");
        }

        if (!string.IsNullOrWhiteSpace(result.Currency) && result.Currency.Length != 3)
            warnings.Add("Currency code is not 3 characters");

        return warnings;
    }
}
