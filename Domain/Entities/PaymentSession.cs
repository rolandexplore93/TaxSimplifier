using Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Domain.Entities;

/// <summary>
/// Payment session initiated by user for a service
/// </summary>
public class PaymentSession : BaseEntity<Guid>
{
    public Guid Id { get; set; }

    /// <summary>
    /// Unique payment reference generated for tracking (e.g., PAY-2024-XXXXXX)
    /// </summary>
    public string PaymentReference { get; set; }

    /// <summary>
    /// User making the payment
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// What the payment is for (from PaymentForService enum)
    /// </summary>
    public PaymentForService PaymentForService { get; set; }

    /// <summary>
    /// Type of service being paid for
    /// </summary>
    public ServiceType ServiceType { get; set; }

    /// <summary>
    /// Reference to ServiceIntent if payment originated from service intent
    /// </summary>
    public Guid? ServiceIntentId { get; set; }

    /// <summary>
    /// Reference to Subscription if payment is for a subscription
    /// </summary>
    public Guid? SubscriptionId { get; set; }

    /// <summary>
    /// When payment was initiated
    /// </summary>
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Payment provider channel (Paystack, Flutterwave, etc.)
    /// </summary>
    public ProviderChannel ProviderChannel { get; set; }

    /// <summary>
    /// Provider-specific reference (e.g., Paystack reference, Flutterwave txRef)
    /// </summary>
    public string? ProviderReference { get; set; }

    /// <summary>
    /// Plan type or Payment Plan (FreeTrial, PayOnce, TwoInstallments, FourInstallments)
    /// </summary>
    public PlanType PlanType { get; set; }

    /// <summary>
    /// Installment number if this is an installment payment, null for full payment
    /// </summary>
    public int? InstallmentNumber { get; set; }

    /// <summary>
    /// Base service cost before VAT
    /// </summary>
    public decimal SubtotalAmount { get; set; }

    /// <summary>
    /// VAT amount
    /// </summary>
    public decimal VATAmount { get; set; }

    /// <summary>
    /// VAT rate applied (e.g., 7.5 for 7.5%)
    /// </summary>
    public decimal VATRate { get; set; }

    /// <summary>
    /// Expected amount before discount (SubtotalAmount + VATAmount)
    /// </summary>
    public decimal ExpectedAmount { get; set; }

    /// <summary>
    /// Applied coupon code (null if no coupon)
    /// </summary>
    public string? CouponCode { get; set; }

    /// <summary>
    /// Discount amount from coupon (0 if no coupon)
    /// </summary>
    public decimal DiscountAmount { get; set; }

    /// <summary>
    /// Final amount user pays (ExpectedAmount - DiscountAmount)
    /// </summary>
    public decimal FinalAmount { get; set; }

    /// <summary>
    /// Current status of the payment.
    /// 
    /// [ConcurrencyCheck] tells EF Core to include this column in the WHERE clause of
    /// every UPDATE statement: UPDATE ... WHERE Id = @id AND PaymentStatus = @originalStatus.
    /// If two webhook requests race, the second request's UPDATE matches zero rows because
    /// the first already changed the status, causing EF to throw DbUpdateConcurrencyException.
    /// This replaces the raw SQL atomic update in TryMarkAsSuccessfulAsync with a
    /// fully EF-native, change-tracker-aware approach that eliminates stale entity overwrites.
    /// </summary>
    [ConcurrencyCheck]
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Initialized;

    /// <summary>
    /// Error code from payment provider if payment failed
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// Error message from payment provider if payment failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Name of person who initiated payment (for receipt/invoice)
    /// </summary>
    public string? NameInitiatedWithPayment { get; set; }

    /// <summary>
    /// When the payment session was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When payment was successfully completed (null if not paid)
    /// </summary>
    public DateTime? PaidAt { get; set; }

    /// <summary>
    /// Currency code (default: NGN)
    /// </summary>
    public string Currency { get; set; } = "NGN";

    /// <summary>
    /// Navigation property to User
    /// </summary>
    public virtual User? User { get; set; }

    /// <summary>
    /// Navigation property to ServiceIntent
    /// </summary>
    public virtual ServiceIntent? ServiceIntent { get; set; }
}
