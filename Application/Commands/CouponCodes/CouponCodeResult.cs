using Domain.Enums;

namespace Application.Commands.CouponCodes;

public class CouponCodeResult
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public DiscountType DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public ServiceType ApplicableService { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public int? MaxUsage { get; set; }
    public int? UsagePerUser { get; set; }
    public int CurrentUsageCount { get; set; }
    public bool IsActive { get; set; }
    public bool IsExpired { get; set; }
    public bool IsUsable { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}
