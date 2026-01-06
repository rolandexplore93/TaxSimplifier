using Domain.Entities;

namespace Application.Interfaces;

public interface ISubscriptionBillingRepository : IRepositoryCrud<SubscriptionBilling, Guid>
{
    Task<SubscriptionBilling?> GetBySubscriptionIdAsync(Guid subscriptionId);
    Task<SubscriptionBilling?> GetNextDueBillingAsync(Guid subscriptionId);
    Task<IEnumerable<SubscriptionBilling>> GetUnpaidBillingsAsync(Guid subscriptionId);
}
