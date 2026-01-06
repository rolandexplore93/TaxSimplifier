using Domain.Entities;

namespace Application.Interfaces;

public interface ISubscriptionRepository : IRepositoryCrud<Subscription, Guid>
{
    Task<Subscription?> GetActiveSubscriptionByUserIdAndTaxYearAsync(Guid userId, int taxYear);
    Task<IEnumerable<Subscription>> GetUserSubscriptionsAsync(Guid userId);
    Task<IEnumerable<Subscription>> GetByUserIdAndYearAsync(Guid userId, int year);
}
