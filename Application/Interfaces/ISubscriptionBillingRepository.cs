using Domain.Entities;

namespace Application.Interfaces;

public interface ISubscriptionBillingRepository : IRepositoryCrud<SubscriptionBilling, Guid>
{
    Task<SubscriptionBilling?> GetBySubscriptionIdAsync(Guid subscriptionId);
}
