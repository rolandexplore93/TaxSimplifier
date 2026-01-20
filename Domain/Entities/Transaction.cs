using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Immutable ledger of all payment transactions
/// </summary>
public class Transaction : BaseEntity<Guid>
{
    public Guid Id { get; set; }

    /// <summary>
    /// User associated with this transaction
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Payment session this transaction belongs to
    /// </summary>
    public Guid PaymentSessionId { get; set; }

    /// <summary>
    /// Provider-specific reference for this transaction
    /// </summary>
    public string ProviderReference { get; set; }

    /// <summary>
    /// What the payment is for (from PaymentForService enum)
    /// </summary>
    public PaymentForService PaymentForService { get; set; }

    /// <summary>
    /// Type of service being paid for
    /// </summary>
    public ServiceType ServiceType { get; set; }

    /// <summary>
    /// Reference to Subscription if applicable
    /// </summary>
    public Guid? SubscriptionId { get; set; }

    /// <summary>
    /// Reference to ServiceIntent if applicable
    /// </summary>
    public Guid? ServiceIntentId { get; set; }

    /// <summary>
    /// Type of transaction (Payment, Refund, Reversal, Chargeback)
    /// </summary>
    public TransactionType TransactionType { get; set; }

    /// <summary>
    /// Subtotal amount before VAT
    /// </summary>
    public decimal SubtotalAmount { get; set; }

    /// <summary>
    /// VAT amount
    /// </summary>
    public decimal VATAmount { get; set; }

    /// <summary>
    /// <summary>
    /// Expected amount before discount (subtotal + VAT)
    /// </summary>
    public decimal ExpectedAmount { get; set; }

    /// <summary>
    /// Discount amount applied (0 if none)
    /// </summary>
    public decimal DiscountAmount { get; set; }

    /// <summary>
    /// Final amount (what the customer actually paid)
    /// </summary>
    public decimal FinalAmount { get; set; }

    /// <summary>
    /// Applied coupon code (nullable)
    /// </summary>
    public string? CouponCode { get; set; }

    /// <summary>
    /// Installment number if payment was part of an installment plan
    /// </summary>
    public int? InstallmentNumber { get; set; }

    /// <summary>
    /// Currency code (default: NGN)
    /// </summary>
    public string Currency { get; set; } = "NGN";

    /// <summary>
    /// Current status of the transaction
    /// </summary>
    public TransactionStatus Status { get; set; }

    /// <summary>
    /// When payment was completed
    /// </summary>
    public DateTime? PaidAt { get; set; }

    /// <summary>
    /// Provider payload/webhook data (JSON)
    /// </summary>
    public string? ProviderPayload { get; set; }

    /// <summary>
    /// When the transaction was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Navigation property to User
    /// </summary>
    public virtual User? User { get; set; }

    /// <summary>
    /// Navigation property to PaymentSession
    /// </summary>
    public virtual PaymentSession? PaymentSession { get; set; }

    /// <summary>
    /// Navigation property to ServiceIntent
    /// </summary>
    public virtual ServiceIntent? ServiceIntent { get; set; }
}
