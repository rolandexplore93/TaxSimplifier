using Domain.Enums;

namespace Application.DTOs.Transaction;

public class TransactionHistoryItemDto
{
    public Guid TransactionId { get; set; }
    public DateTime TransactionDate { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string TransactionReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal VAT { get; set; }
    public decimal Discount { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "NGN";
    public string TransactionStatus { get; set; }
    public string TransactionType { get; set; }
    public int? InstallmentNumber { get; set; }
    public string? CouponCode { get; set; }

    // For Refund and Withdrawal transactions
    public decimal? Fee { get; set; }
    public BeneficiaryDto? Beneficiary { get; set; }
}

public class BeneficiaryDto
{
    public string Name { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
}
