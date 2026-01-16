using Domain.Entities;

namespace Application.Interfaces;

public interface ISubscriptionRepository : IRepositoryCrud<Subscription, Guid>
{
    Task<Subscription?> GetActiveSubscriptionByUserIdAndTaxYearAsync(Guid userId, int taxYear);
    Task<IEnumerable<Subscription>> GetUserSubscriptionsAsync(Guid userId);
    Task<IEnumerable<Subscription>> GetByUserIdAndYearAsync(Guid userId, int year);
    Task<IEnumerable<Subscription>> GetActiveSubscriptionsByUserIdAndTaxYearAsync(Guid userId, int taxYear);
    Task<Subscription?> GetActiveSubscriptionByUserIdYearAndTinAsync(Guid userId, int taxYear, string tin);
    Task<bool> HasActiveSubscriptionInSameGroupAsync(Guid userId, int taxYear, int packageKey);
}
