using Domain.Enums;

namespace Domain.Helpers;

/// <summary>
/// Centralised helper for converting domain enums and values into user-readable display strings.
/// </summary>
public static class DisplayNameHelper
{
    public static string GetServiceTypeDisplayName(ServiceType serviceType) => serviceType switch
    {
        ServiceType.TaxReturns => "Tax Returns",
        ServiceType.TIN => "TIN Registration",
        ServiceType.CAC => "CAC Registration",
        ServiceType.NIN => "NIN Verification",
        ServiceType.Consultation => "Tax Consultation",
        _ => serviceType.ToString()
    };

    public static string GetPlanTypeDisplayName(PlanType planType) => planType switch
    {
        PlanType.FreeTrial => "Free Trial",
        PlanType.PayOnce => "Pay Once",
        PlanType.TwoInstallments => "2 Installments",
        PlanType.FourInstallments => "4 Installments",
        _ => planType.ToString()
    };

    public static string GetSubscriptionStatusDisplayName(SubscriptionStatus status) => status switch
    {
        SubscriptionStatus.Active => "Active",
        SubscriptionStatus.FreeTrial => "Free Trial",
        SubscriptionStatus.Pause => "Paused",
        SubscriptionStatus.Expired => "Expired",
        SubscriptionStatus.Paused_FreeTrialExpired => "Free Trial Expired",
        SubscriptionStatus.Paused_PaymentDue => "Payment Due",
        SubscriptionStatus.Paused_PlanUpgradeRequired => "Plan Upgrade Required",
        SubscriptionStatus.Terminated_NoInstallmentPaymentMade => "Terminated - No Installment Payment",
        SubscriptionStatus.Terminated_NoUpgradingPaymentMade => "Terminated - No Upgrade Payment",
        SubscriptionStatus.Terminated => "Terminated",
        SubscriptionStatus.InActive => "Inactive",
        _ => "Unknown"
    };

    public static string GetTaxFilingStatusDisplayName(TaxFilingStatus status) => status switch
    {
        TaxFilingStatus.NotStarted => "Not Started",
        TaxFilingStatus.BookkeepingOngoing => "Bookkeeping Ongoing",
        TaxFilingStatus.IncomeExpenseReconciliation => "Income/Expense Reconciliation",
        TaxFilingStatus.FinancialStatementPreparation => "Financial Statement Preparation",
        TaxFilingStatus.TaxFilingInprogress => "Tax Filing In Progress",
        TaxFilingStatus.InvoiceSentToTaxPayer => "Invoice Sent",
        TaxFilingStatus.InvoicePaidByTaxPayer => "Invoice Paid",
        TaxFilingStatus.AwaitingTaxClearance => "Awaiting Tax Clearance",
        TaxFilingStatus.TaxFilingCompleted => "Completed",
        _ => "Unknown"
    };

    public static string GetClearedForTaxFilingDisplayName(ClearedForTaxFiling status) => status switch
    {
        ClearedForTaxFiling.NotCleared => "Not Cleared",
        ClearedForTaxFiling.OnHold => "On Hold",
        ClearedForTaxFiling.Cleared => "Cleared",
        _ => "Unknown"
    };

    public static string GetBillingStatusDisplayName(BillingStatus status) => status switch
    {
        BillingStatus.None => "No Billing",
        BillingStatus.OnTrack => "On Track",
        BillingStatus.PastDue => "Past Due",
        BillingStatus.Settled => "Settled",
        _ => status.ToString()
    };

    public static string GetVATRegistrationStatusDisplayName(VATRegistrationStatus status) => status switch
    {
        VATRegistrationStatus.NotSet => "Not Set",
        VATRegistrationStatus.Registered => "Registered",
        VATRegistrationStatus.NotRegistered => "Not Registered",
        VATRegistrationStatus.NotSure => "Not Sure",
        _ => "Unknown"
    };

    /// <summary>
    /// Date-aware display for VAT remittance status.
    /// When status is NotStarted, derives display from today's date relative to the FMT cut-off and warning threshold.
    /// </summary>
    public static string GetVATRemittanceStatusDisplayName(
        VATRemittanceStatus status,
        DateTime today,
        DateTime cutoffDate,
        DateTime warningThresholdDate) => status switch
    {
        VATRemittanceStatus.Processing => "Processing",
        VATRemittanceStatus.FiledByUser => "Filed",
        VATRemittanceStatus.FiledByFMT => "Filed by FMT",
        VATRemittanceStatus.ProcessingOverdue => "Processing Overdue",
        VATRemittanceStatus.Overdue => "Overdue",
        VATRemittanceStatus.NotStarted when today > cutoffDate => "Overdue",
        VATRemittanceStatus.NotStarted when today > warningThresholdDate => "Due Soon",
        VATRemittanceStatus.NotStarted => "Not Filed",
        _ => "Unknown"
    };

    public static string GetPaymentForServiceDisplayName(PaymentForService paymentFor) => paymentFor switch
    {
        PaymentForService.TaxReturnsFullPayment => "Tax Returns - Full Payment",
        PaymentForService.TaxReturnsPlanUpgrade => "Tax Returns - Plan Upgrade",
        PaymentForService.TaxReturnsInstallment1 => "Tax Returns - Installment 1",
        PaymentForService.TaxReturnsInstallment2 => "Tax Returns - Installment 2",
        PaymentForService.TaxReturnsInstallment3 => "Tax Returns - Installment 3",
        PaymentForService.TaxReturnsInstallment4 => "Tax Returns - Installment 4",
        PaymentForService.TaxReturnsComplete => "Tax Returns - Final Payment",
        PaymentForService.TINRegistration => "TIN Registration",
        PaymentForService.CACRegistration => "CAC Registration",
        PaymentForService.NINRegistration => "NIN Registration",
        PaymentForService.TaxConsultation => "Tax Consultation",
        PaymentForService.Refund_TaxReturns => "Refund - Tax Returns",
        PaymentForService.Refund_TIN => "Refund - TIN Registration",
        PaymentForService.Refund_CAC => "Refund - CAC Registration",
        PaymentForService.Refund_NIN => "Refund - NIN Registration",
        PaymentForService.Refund_TaxConsultation => "Refund - Tax Consultation",
        PaymentForService.Withdrawal_Referrer => "Referral Earnings Withdrawal",
        _ => paymentFor.ToString()
    };
}
