using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces;

public interface ISubscriptionService
{
    Task<Subscription> CreateFreeTrialSubscriptionAsync(
        Guid userId,
        FMTClass fmtClass,
        int taxYear,
        string? businessName = null,
        Guid? serviceIntentId = null);

    //Task<Subscription> CreatePaidSubscriptionAsync(
    //    Guid userId,
    //    Guid fmtClassId,
    //    int taxYear,
    //    string tin,
    //    PlanType planType,
    //    Guid paymentSessionId,
    //    Guid? serviceIntentId = null);

    /// <summary>
    /// Scan and expire due free trial subscriptions. Updates Subscription and ServiceIntent statuses.
    /// </summary>
    Task ExpireDueFreeTrialsAsync(CancellationToken cancellationToken = default);
}
