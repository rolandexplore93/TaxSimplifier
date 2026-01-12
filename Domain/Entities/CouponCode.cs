using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Coupon code for discounts on services
/// </summary>
public class CouponCode : BaseEntity<Guid>
{
    public string Code { get; set; }

    public DiscountType DiscountType { get; set; }

    public decimal DiscountValue { get; set; }

    public ServiceType ApplicableService { get; set; }

    public DateTime ValidFrom { get; set; }

    public DateTime ValidTo { get; set; }

    public int? MaxUsage { get; set; }

    public int CurrentUsageCount { get; set; } = 0;

    public int? UsagePerUser { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ModifiedAt { get; set; }
}
