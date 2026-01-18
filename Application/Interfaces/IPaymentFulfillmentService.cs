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
    //Task FulfillDirectTaxPlanPaymentAsync(Guid paymentSessionId, Guid userId, Guid fmtClassId, PlanType planType, int taxYear);

    /// <summary>
    /// Fulfill tax plan subscription payment from InitializeTaxPlanPaymentCommand flow.
    /// Handles new subscriptions, upgrades from free trial, and installment payments.
    /// </summary>
    /// <param name="paymentSessionId">The payment session ID</param>
    /// <param name="userId">The user ID</param>
    /// <param name="subscriptionId">Existing subscription ID (null for new subscription)</param>
    /// <param name="fmtClassId">The FMT class/package ID</param>
    /// <param name="planType">The payment plan type</param>
    /// <param name="taxYear">The tax year</param>
    /// <param name="tin">Tax Identification Number (required for new subscriptions)</param>
    /// <param name="installmentNumber">Current installment number being paid (null for full payment)</param>
    /// <param name="serviceValue">The service value being fulfilled (per-installment amount before discount).
    /// This is what gets tracked in SubscriptionBilling.AmountPaid, not the actual cash paid.</param>
    Task FulfillTaxPlanSubscriptionPaymentAsync(
        Guid paymentSessionId,
        Guid userId,
        Guid? subscriptionId,
        Guid fmtClassId,
        PlanType planType,
        int taxYear,
        string? tin,
        int? installmentNumber,
        decimal serviceValue);
}
