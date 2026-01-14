using Domain.Entities;

namespace Application.Interfaces;

public interface ICouponCodeRepository : IRepositoryCrud<CouponCode, Guid>
{
    Task<CouponCode?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    /// <summary>
    /// Atomically increments CurrentUsageCount for a given coupon code if it has not reached MaxUsage.
    /// Returns true if increment succeeded, false if the coupon was not found or already at max usage.
    /// </summary>
    Task<bool> TryIncrementUsageAsync(string code, CancellationToken cancellationToken = default);
}
