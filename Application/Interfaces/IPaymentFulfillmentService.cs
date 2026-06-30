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
    /// <param name="paymentSessionId">The payment session ID</param>
    /// <param name="serviceIntentId">The service intent ID</param>
    /// <param name="userId">The user ID</param>
    /// <param name="businessName">Business/company name (required for PIT_Business/CIT_Company)</param>
    /// <param name="serviceValue">The service value being fulfilled (per-installment amount before discount)</param>
    /// <returns>The created SubscriptionId, or null if already fulfilled (idempotency)</returns>
    Task<Guid?> FulfillServiceIntentPaymentAsync(
        Guid paymentSessionId,
        Guid serviceIntentId,
        Guid userId,
        string? businessName,
        decimal serviceValue);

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
    /// <param name="businessName">Business/company name (required for new PIT_Business/CIT_Company subscriptions)</param>
    /// <param name="installmentNumber">Current installment number being paid (null for full payment)</param>
    /// <param name="serviceValue">The service value being fulfilled (per-installment amount before discount).
    /// This is what gets tracked in SubscriptionBilling.AmountPaid, not the actual cash paid.</param>
    /// <returns>The SubscriptionId (created or existing), or null if fulfillment was skipped</returns>
    Task<Guid?> FulfillTaxPlanSubscriptionPaymentAsync(
        Guid paymentSessionId,
        Guid userId,
        Guid? subscriptionId,
        Guid fmtClassId,
        PlanType planType,
        int taxYear,
        string? businessName,
        int? installmentNumber,
        decimal serviceValue);

    /// <summary>
    /// Fulfill a Tax Practitioner (TPN) tax-profile activation payment.
    /// For each tax filing case, marks its subscription <see cref="Domain.Enums.SubscriptionStatus.Active"/>
    /// and settles its billing (PayOnce, fully paid).
    /// </summary>
    /// <param name="paymentSessionId">The payment session ID</param>
    /// <param name="userId">The TPN user ID who made the payment</param>
    /// <param name="taxFilingCaseIds">The tax filing case (tax profile) IDs being activated</param>
    /// <param name="pricePerProfile">The flat price charged per activated tax profile (before VAT/discount)</param>
    Task FulfillTaxProfileActivationPaymentAsync(
        Guid paymentSessionId,
        Guid userId,
        List<Guid> taxFilingCaseIds,
        decimal pricePerProfile);
}