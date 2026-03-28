using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
using Domain.Enums;
using Domain.Helpers;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class PaymentCalculationService : IPaymentCalculationService
{
    private readonly ICouponCodeRepository _couponCodeRepository;
    private readonly IPaymentSessionRepository _paymentSessionRepository;
    private readonly PaymentSettings _paymentSettings;

    public PaymentCalculationService(
        ICouponCodeRepository couponCodeRepository,
        IPaymentSessionRepository paymentSessionRepository,
        IOptions<PaymentSettings> paymentSettings)
    {
        _couponCodeRepository = couponCodeRepository;
        _paymentSessionRepository = paymentSessionRepository;
        _paymentSettings = paymentSettings.Value;
    }

    public async Task<CouponValidationResult> ValidateAndCalculateDiscountAsync(
        string? couponCode,
        decimal subtotalAmount,
        Guid userId,
        ServiceType applicableService)
    {
        // No coupon provided
        if (string.IsNullOrWhiteSpace(couponCode))
            return CouponValidationResult.NoCoupon();

        var normalizedCode = couponCode.Trim().ToUpperInvariant();
        var coupon = await _couponCodeRepository.GetByCodeAsync(normalizedCode);
        if (coupon == null || !coupon.IsActive)
        {
            return CouponValidationResult.Failure(ErrorCodes.CouponInvalid, "Invalid or inactive coupon code");
        }

        // Validate date range
        var now = DateTime.UtcNow;
        if (coupon.ValidFrom > now || coupon.ValidTo < now)
        {
            return CouponValidationResult.Failure(ErrorCodes.CouponExpiredOrNotYetValid, "Coupon code is expired or not yet valid");
        }

        // Validate applicable service
        if (coupon.ApplicableService != applicableService)
        {
            return CouponValidationResult.Failure(ErrorCodes.CouponNotApplicable, "Coupon is not applicable to this service");
        }

        // Validate max usage
        if (coupon.MaxUsage.HasValue && coupon.CurrentUsageCount >= coupon.MaxUsage.Value)
        {
            return CouponValidationResult.Failure(ErrorCodes.CouponMaxUsageReached, "Coupon usage limit reached");
        }

        // Validate per-user usage
        if (coupon.UsagePerUser.HasValue)
        {
            var userUsageCount = await _paymentSessionRepository.CountAsync(
                p => p.CouponCode == normalizedCode && p.UserId == userId);
            if (userUsageCount >= coupon.UsagePerUser.Value)
            {
                return CouponValidationResult.Failure(ErrorCodes.CouponUsagePerUserExceeded, "You have exceeded the usage limit for this coupon");
            }
        }

        // Calculate discount amount
        decimal discountAmount;
        if (coupon.DiscountType == DiscountType.Percentage)
        {
            discountAmount = Math.Round(subtotalAmount * (coupon.DiscountValue / 100m), 2);
        }
        else
        {
            discountAmount = coupon.DiscountValue;
        }

        // Cap discount at subtotal
        if (discountAmount > subtotalAmount)
            discountAmount = subtotalAmount;

        return CouponValidationResult.Success(normalizedCode, discountAmount);
    }

    public PaymentBreakdown CalculatePaymentBreakdown(
        decimal subtotalAmount,
        decimal discountAmount,
        decimal vatRate)
    {
        var discountedSubtotal = subtotalAmount - discountAmount;
        var vatAmount = Math.Round(discountedSubtotal * (vatRate / 100m), 2);
        var finalAmount = discountedSubtotal + vatAmount;

        return new PaymentBreakdown
        {
            ExpectedAmount = subtotalAmount,
            DiscountAmount = discountAmount,
            SubtotalAmount = discountedSubtotal,
            VATAmount = vatAmount,
            VATRate = vatRate,
            FinalAmount = finalAmount
        };
    }

    public decimal CalculatePerInstallmentAmount(decimal totalPrice, PlanType planType)
    {
        var totalInstallments = DomainUtil.GetTotalInstallments(planType);
        return Math.Round(totalPrice / totalInstallments, 2);
    }

    public string GeneratePaymentReference()
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var random = new Random().Next(1000, 9999);
        return $"PAY{timestamp}FMT{random}NG";
    }
}
