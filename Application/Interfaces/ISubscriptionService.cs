using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces;

public interface ISubscriptionService
{
    Task<Subscription> CreateFreeTrialSubscriptionAsync(
        Guid userId,
        Guid fmtClassId,
        int taxYear,
        string tin,
        Guid? serviceIntentId = null);

    Task<Subscription> CreatePaidSubscriptionAsync(
        Guid userId,
        Guid fmtClassId,
        int taxYear,
        string tin,
        PlanType planType,
        Guid paymentSessionId,
        Guid? serviceIntentId = null);
}
