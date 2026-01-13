using Domain.Entities;

namespace Application.Interfaces;

public interface ICouponCodeRepository : IRepositoryCrud<CouponCode, Guid>
{
    Task<CouponCode?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
}
