using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces;

public interface IReferralWithdrawalRepository : IRepositoryCrud<ReferralWithdrawal, Guid>
{
    Task<IEnumerable<ReferralWithdrawal>> GetByUserIdAsync(Guid userId);
    Task<int> GetTodayWithdrawalCountAsync(Guid userId);
    Task<IEnumerable<ReferralWithdrawal>> GetPendingWithdrawalsAsync();
    Task<ReferralWithdrawal?> GetByReferenceNumberAsync(string referenceNumber);
}
