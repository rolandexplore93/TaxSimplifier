using Domain.Entities;

namespace Application.Interfaces;

public interface ISubscriptionRepository : IRepositoryCrud<Subscription, Guid>
{
    Task<IEnumerable<Subscription>> GetUserSubscriptionsAsync(Guid userId);
    Task<IEnumerable<Subscription>> GetByUserIdAndYearAsync(Guid userId, int year);
    Task<IEnumerable<Subscription>> GetActiveSubscriptionsByUserIdAndTaxYearAsync(Guid userId, int taxYear);
    Task<Subscription?> GetActiveSubscriptionByUserIdYearAndTinAsync(Guid userId, int taxYear, string tin);
}
