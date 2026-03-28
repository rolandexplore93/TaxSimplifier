using Application.Exceptions;
using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces;

public interface IPaymentCalculationService
{
    /// <summary>
    /// Validates a coupon code and calculates the discount amount
    /// </summary>
    /// <param name="couponCode">The coupon code to validate (can be null/empty)</param>
    /// <param name="subtotalAmount">The base amount before discount</param>
    /// <param name="userId">The user applying the coupon</param>
    /// <param name="applicableService">The service type the coupon should apply to</param>
    /// <returns>Validated coupon result with discount amount</returns>
    Task<CouponValidationResult> ValidateAndCalculateDiscountAsync(
        string? couponCode,
        decimal subtotalAmount,
        Guid userId,
        ServiceType applicableService);

    /// <summary>
    /// Calculates the full payment breakdown including VAT
    /// </summary>
    /// <param name="subtotalAmount">The base service amount (per-installment for installment plans)</param>
    /// <param name="discountAmount">The discount amount from coupon</param>
    /// <param name="vatRate">The VAT rate percentage</param>
    /// <returns>Payment breakdown with all calculated amounts</returns>
    PaymentBreakdown CalculatePaymentBreakdown(
        decimal subtotalAmount,
        decimal discountAmount,
        decimal vatRate);

    /// <summary>
    /// Calculates the per-installment amount for a given plan type and total price
    /// </summary>
    /// <param name="totalPrice">The total subscription price</param>
    /// <param name="planType">The payment plan type</param>
    /// <returns>Amount per installment</returns>
    decimal CalculatePerInstallmentAmount(decimal totalPrice, PlanType planType);

    /// <summary>
    /// Generates a unique payment reference
    /// </summary>
    /// <returns>A unique payment reference string</returns>
    string GeneratePaymentReference();
}

/// <summary>
/// Result of coupon validation
/// </summary>
public class CouponValidationResult
{
    public bool IsValid { get; set; }
    public string? NormalizedCouponCode { get; set; }
    public decimal DiscountAmount { get; set; }
    public ErrorCodes ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }

    public static CouponValidationResult Success(string? normalizedCode, decimal discountAmount) => new()
    {
        IsValid = true,
        NormalizedCouponCode = normalizedCode,
        DiscountAmount = discountAmount
    };

    public static CouponValidationResult NoCoupon() => new()
    {
        IsValid = true,
        NormalizedCouponCode = null,
        DiscountAmount = 0
    };

    public static CouponValidationResult Failure(ErrorCodes errorCode, string errorMessage) => new()
    {
        IsValid = false,
        ErrorCode = errorCode,
        ErrorMessage = errorMessage,
        DiscountAmount = 0
    };
}

public class PaymentBreakdown
{
    /// <summary>
    /// Original service amount before discount (ExpectedAmount)
    /// </summary>
    public decimal ExpectedAmount { get; set; }

    /// <summary>
    /// Discount amount from coupon
    /// </summary>
    public decimal DiscountAmount { get; set; }

    /// <summary>
    /// Amount after discount but before VAT (SubtotalAmount)
    /// </summary>
    public decimal SubtotalAmount { get; set; }

    /// <summary>
    /// VAT amount calculated on subtotal
    /// </summary>
    public decimal VATAmount { get; set; }

    /// <summary>
    /// VAT rate used for calculation
    /// </summary>
    public decimal VATRate { get; set; }

    /// <summary>
    /// Final amount to be paid (SubtotalAmount + VATAmount)
    /// </summary>
    public decimal FinalAmount { get; set; }

    /// <summary>
    /// The service value being fulfilled (ExpectedAmount, used for billing tracking)
    /// This represents what the user is getting, not what they paid
    /// </summary>
    public decimal ServiceValue => ExpectedAmount;
}
