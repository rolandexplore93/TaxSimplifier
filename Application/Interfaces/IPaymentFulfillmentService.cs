using Domain.Enums;

namespace Application.Interfaces;

/// <summary>
/// Service responsible for fulfilling business logic after successful payment
/// </summary>
public interface IPaymentFulfillmentService
{
    /// <summary>
    /// Fulfill payment linked to ServiceIntent (create Subscription + TaxFilingCase + SubscriptionBilling)
    /// </summary>
    Task FulfillServiceIntentPaymentAsync(Guid paymentSessionId, Guid serviceIntentId, Guid userId);

    /// <summary>
    /// Fulfill direct tax plan payment (no ServiceIntent - user initiated from dashboard)
    /// </summary>
    Task FulfillDirectTaxPlanPaymentAsync(Guid paymentSessionId, Guid userId, Guid fmtClassId, PlanType planType, int taxYear);
}
