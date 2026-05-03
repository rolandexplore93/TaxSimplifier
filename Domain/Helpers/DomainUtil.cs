using Domain.Entities;
using Domain.Enums;

namespace Domain.Helpers;

public static class DomainUtil
{
    /// <summary>
    /// Calculates the next installment due date based on subscription period.
    /// The subscription period (start to Dec 31) is divided equally by total installments.
    /// Example: 4 installments from Jan 10 = Jan 10, Apr 10, Jul 10, Oct 10
    /// </summary>
    /// <param name="subscriptionStartDate">The date the subscription started (first payment date)</param>
    /// <param name="taxYear">The tax year (subscription ends Dec 31 of this year)</param>
    /// <param name="planType">The plan type to determine total installments</param>
    /// <param name="currentInstallmentNumber">The installment number just paid (1-based)</param>
    /// <returns>Next installment due date, or null if all installments are paid</returns>
    public static DateTime? CalculateNextInstallmentDueDate(
        DateTime subscriptionStartDate,
        int taxYear,
        PlanType planType,
        int currentInstallmentNumber)
    {
        var totalInstallments = GetTotalInstallments(planType);

        // No more installments due
        if (currentInstallmentNumber >= totalInstallments)
            return null;

        // PayOnce has no future installments
        if (planType == PlanType.PayOnce)
            return null;

        var subscriptionEndDate = new DateTime(taxYear, 12, 31);
        var totalDays = (subscriptionEndDate - subscriptionStartDate).TotalDays;

        // Calculate interval between installments
        var intervalDays = totalDays / totalInstallments;

        // Next installment is currentInstallmentNumber (0-indexed would be currentInstallmentNumber)
        // Since currentInstallmentNumber is 1-based and represents "just paid", next is currentInstallmentNumber * interval
        var nextInstallmentDate = subscriptionStartDate.AddDays(intervalDays * currentInstallmentNumber);

        // Ensure the date doesn't exceed subscription end
        if (nextInstallmentDate > subscriptionEndDate)
            return null;

        return nextInstallmentDate;
    }

    /// <summary>
    /// Calculates the amount due for the next installment payment.
    /// For installment plans: per-installment amount (handles rounding on last installment).
    /// For all other plans (PayOnce, FreeTrial): the full balance remaining.
    /// </summary>
    public static decimal CalculateNextInstallmentAmount(decimal price, decimal balanceRemaining, PlanType planType)
    {
        if (balanceRemaining <= 0) return 0;

        var totalInstallments = GetTotalInstallments(planType);
        if (totalInstallments <= 1) return balanceRemaining;

        var perInstallmentAmount = Math.Round(price / totalInstallments, 2);
        return Math.Min(perInstallmentAmount, balanceRemaining);
    }
    public static string GetTaxCategoryGroup(TaxReturnsPackageKey key)
    {
        return GetTaxCategoryGroup((int)key);
    }

    public static string GetTaxCategoryGroup(int pk)
    {
        if (pk >= 1000 && pk < 2000) return TaxCategoryName.PIT_Individuals;
        if (pk >= 2000 && pk < 3000) return TaxCategoryName.PIT_Business;
        if (pk >= 3000 && pk < 6000) return TaxCategoryName.CIT_Company;
        return "UNKNOWN";
    }

    /// <summary>
    /// Gets the total subscription price based on plan type.
    /// </summary>
    /// <param name="fmtClass">The FMTClass containing pricing information</param>
    /// <param name="planType">The payment plan type</param>
    /// <returns>Total subscription price for the plan</returns>
    public static decimal GetTotalPrice(FMTClass fmtClass, PlanType planType)
    {
        return planType switch
        {
            PlanType.PayOnce => fmtClass.CostForPayOnce,
            // Both TwoInstallments and FourInstallments use CostForFourInstallment as the installment base
            // When CostForTwoInstallment is added to FMTClass, update this to use it for TwoInstallments
            PlanType.TwoInstallments => fmtClass.CostForFourInstallment,
            PlanType.FourInstallments => fmtClass.CostForFourInstallment,
            PlanType.FreeTrial => 0m,
            _ => fmtClass.CostForPayOnce
        };
    }

    /// <summary>
    /// Gets the total number of installments for a given plan type
    /// </summary>
    public static int GetTotalInstallments(PlanType planType)
    {
        return planType switch
        {
            PlanType.PayOnce => 1,
            PlanType.TwoInstallments => 2,
            PlanType.FourInstallments => 4,
            _ => 1
        };
    }

    /// <summary>
    /// Determines the correct installment number based on paid count and plan type
    /// Returns null for PayOnce plans
    /// </summary>
    public static int? GetInstallmentNumber(PlanType planType, int paidInstallmentCount)
    {
        if (planType == PlanType.PayOnce)
            return null;

        return paidInstallmentCount + 1;
    }

    /// <summary>
    /// Determines the correct PaymentForService enum value for tax returns payments
    /// </summary>
    /// <param name="planType">The plan type (PayOnce, TwoInstallments, FourInstallments)</param>
    /// <param name="subscriptionStatus">Current subscription status (for upgrade detection)</param>
    /// <param name="installmentNumber">The installment number being paid (1-based)</param>
    public static PaymentForService GetTaxReturnsPaymentForService(
        PlanType planType,
        SubscriptionStatus? subscriptionStatus,
        int? installmentNumber)
    {
        // Plan upgrade takes precedence
        if (subscriptionStatus == SubscriptionStatus.Paused_PlanUpgradeRequired)
            return PaymentForService.TaxReturnsPlanUpgrade;

        // Full payment for PayOnce
        if (planType == PlanType.PayOnce)
            return PaymentForService.TaxReturnsFullPayment;

        // Installment payments
        if (!installmentNumber.HasValue || installmentNumber < 1)
            return PaymentForService.TaxReturnsInstallment1;

        var totalInstallments = GetTotalInstallments(planType);

        // Final installment maps to TaxReturnsComplete
        if (installmentNumber >= totalInstallments)
            return PaymentForService.TaxReturnsComplete;

        // Map to specific installment enum
        return installmentNumber.Value switch
        {
            1 => PaymentForService.TaxReturnsInstallment1,
            2 => PaymentForService.TaxReturnsInstallment2,
            3 => PaymentForService.TaxReturnsInstallment3,
            4 => PaymentForService.TaxReturnsInstallment4,
            _ => PaymentForService.TaxReturnsInstallment1
        };
    }

    /// <summary>
    /// Determines the correct PaymentForService enum value based on service type.
    /// For non-TaxReturns services, returns the corresponding single payment type.
    /// Note: For TaxReturns, use GetTaxReturnsPaymentForService for proper installment handling.
    /// </summary>
    public static PaymentForService GetNonTaxPaymentForService(ServiceType serviceType)
    {
        return serviceType switch
        {
            ServiceType.TIN => PaymentForService.TINRegistration,
            ServiceType.NIN => PaymentForService.NINRegistration,
            ServiceType.CAC => PaymentForService.CACRegistration,
            ServiceType.Consultation => PaymentForService.TaxConsultation,
            ServiceType.Trademarking => PaymentForService.Trademarking,
            _ => throw new ArgumentException($"Service type {serviceType} is not supported for non-tax payment")
        };
    }

    /// <summary>
    /// Determines the correct PaymentForService for refund transactions based on original service type.
    /// </summary>
    public static PaymentForService GetRefundPaymentForService(ServiceType originalServiceType)
    {
        return originalServiceType switch
        {
            ServiceType.TaxReturns => PaymentForService.Refund_TaxReturns,
            ServiceType.TIN => PaymentForService.Refund_TIN,
            ServiceType.CAC => PaymentForService.Refund_CAC,
            ServiceType.NIN => PaymentForService.Refund_NIN,
            ServiceType.Consultation => PaymentForService.Refund_TaxConsultation,
            _ => PaymentForService.Refund_TaxReturns
        };
    }

    /// <summary>
    /// Determines the correct PaymentForService for withdrawal transactions.
    /// </summary>
    public static PaymentForService GetWithdrawalPaymentForService(ServiceType withdrawalType)
    {
        return withdrawalType switch
        {
            ServiceType.ReferralBonus => PaymentForService.Withdrawal_Referrer,
            _ => PaymentForService.Withdrawal_Referrer
        };
    }

    /// <summary>
    /// Returns a user-readable display string for PaymentForService enum.
    /// </summary>
    public static string GetPaymentForServiceDisplayName(PaymentForService paymentFor)
    {
        return paymentFor switch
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

    /// <summary>
    /// Determines the correct PaymentForService enum value based on service type
    /// For non-TaxReturns services, returns the corresponding single payment type
    /// </summary>
    [Obsolete("Use GetNonTaxPaymentForService for non-tax services or GetTaxReturnsPaymentForService for tax services")]
    public static PaymentForService GetPaymentForServiceByType(ServiceType serviceType)
    {
        return serviceType switch
        {
            ServiceType.TIN => PaymentForService.TINRegistration,
            ServiceType.NIN => PaymentForService.NINRegistration,
            ServiceType.CAC => PaymentForService.CACRegistration,
            ServiceType.Consultation => PaymentForService.TaxConsultation,
            ServiceType.Trademarking => PaymentForService.TaxConsultation,
            // TaxReturns should use GetTaxReturnsPaymentForService for proper installment handling
            ServiceType.TaxReturns => PaymentForService.TaxReturnsFullPayment,
            _ => PaymentForService.TaxReturnsFullPayment
        };
    }

    /// <summary>
    /// Determines the correct BillingStatus based on payment state
    /// </summary>
    /// <param name="planType">The plan type</param>
    /// <param name="balanceRemaining">Remaining balance to pay</param>
    /// <param name="installmentNumber">Current installment number paid</param>
    /// <returns>Appropriate BillingStatus</returns>
    public static BillingStatus GetBillingStatus(PlanType planType, decimal balanceRemaining, int? installmentNumber)
    {
        // Fully paid
        if (balanceRemaining <= 0)
            return BillingStatus.Settled;

        // PayOnce should always be settled after payment
        if (planType == PlanType.PayOnce)
            return BillingStatus.Settled;

        // Installment plan with remaining balance - on track (not past due yet)
        return BillingStatus.OnTrack;
    }

    /// <summary>
    /// Maps PlanType to the corresponding BillingPlan
    /// </summary>
    public static BillingPlan GetBillingPlan(PlanType planType)
    {
        return planType switch
        {
            PlanType.PayOnce => BillingPlan.PayOnce,
            PlanType.TwoInstallments => BillingPlan.TwoInstallments,
            PlanType.FourInstallments => BillingPlan.FourInstallments,
            _ => BillingPlan.PayOnce
        };
    }

    /// <summary>
    /// Returns a user-readable display string for SubscriptionStatus enum.
    /// </summary>
    public static string GetSubscriptionStatusDisplayName(SubscriptionStatus status)
    {
        return status switch
        {
            SubscriptionStatus.Active => "Active",
            SubscriptionStatus.FreeTrial => "Free Trial",
            SubscriptionStatus.Pause => "Paused",
            SubscriptionStatus.Expired => "Expired",
            SubscriptionStatus.Paused_FreeTrialExpired => "Free Trial Expired",
            SubscriptionStatus.Paused_PaymentDue => "Payment Due",
            SubscriptionStatus.Paused_PlanUpgradeRequired => "Plan Upgrade Required",
            SubscriptionStatus.Terminated_NoPaymentMade => "Terminated - No Payment",
            SubscriptionStatus.Terminated_NoUpgradingPaymentMade => "Terminated - No Upgrade Payment",
            SubscriptionStatus.Terminated => "Terminated",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Returns a user-readable display string for TaxFilingStatus enum.
    /// </summary>
    public static string GetTaxFilingStatusDisplayName(TaxFilingStatus status)
    {
        return status switch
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
    }

    /// <summary>
    /// Returns a user-readable display string for ClearedForTaxFiling enum.
    /// </summary>
    public static string GetClearedForTaxFilingDisplayName(ClearedForTaxFiling status)
    {
        return status switch
        {
            ClearedForTaxFiling.NotCleared => "Not Cleared",
            ClearedForTaxFiling.OnHold => "On Hold",
            ClearedForTaxFiling.Cleared => "Cleared",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Returns a user-readable display string for PlanType.
    /// </summary>
    public static string GetPlanTypeDisplayName(PlanType planType) => planType switch
    {
        PlanType.FreeTrial => "Free Trial",
        PlanType.PayOnce => "Pay Once",
        PlanType.TwoInstallments => "2 Installments",
        PlanType.FourInstallments => "4 Installments",
        _ => planType.ToString()
    };

    /// <summary>
    /// Returns a user-readable display string for BillingStatus.
    /// </summary>
    public static string GetBillingStatusDisplayName(BillingStatus status) => status switch
    {
        BillingStatus.None => "No Billing",
        BillingStatus.OnTrack => "On Track",
        BillingStatus.PastDue => "Past Due",
        BillingStatus.Settled => "Settled",
        _ => status.ToString()
    };

    /// <summary>
    /// Returns a user-readable display string for VATRemittanceStatus with date-aware logic.
    /// When the status is NotStarted, the display is derived from today's date relative to
    /// the FMT processing cut-off and warning threshold dates.
    /// </summary>
    /// <param name="status">The stored remittance status</param>
    /// <param name="today">The current date (UTC) used for date comparisons</param>
    /// <param name="cutoffDate">FMT processing cut-off date (14th of following month)</param>
    /// <param name="warningThresholdDate">Warning threshold date (3 days before cutoff, i.e. 11th)</param>
    public static string GetVATRemittanceStatusDisplayName(VATRemittanceStatus status, DateTime today, DateTime cutoffDate, DateTime warningThresholdDate)
    {
        return status switch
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
    }

    /// <summary>
    /// Returns a user-readable display string for VATRegistrationStatus enum.
    /// </summary>
    public static string GetVATRegistrationStatusDisplayName(VATRegistrationStatus status) => status switch
    {
        VATRegistrationStatus.NotSet => "Not Set",
        VATRegistrationStatus.Registered => "Registered",
        VATRegistrationStatus.NotRegistered => "Not Registered",
        VATRegistrationStatus.NotSure => "Not Sure",
        _ => "Unknown"
    };

    /// <summary>
    /// Maps a month number (1–12) to the corresponding VATRemittanceSingle PaymentForService enum value.
    /// </summary>
    public static PaymentForService GetVATRemittanceSinglePaymentForService(int month) => month switch
    {
        1 => PaymentForService.VATRemittanceSingleJanuary,
        2 => PaymentForService.VATRemittanceSingleFebruary,
        3 => PaymentForService.VATRemittanceSingleMarch,
        4 => PaymentForService.VATRemittanceSingleApril,
        5 => PaymentForService.VATRemittanceSingleMay,
        6 => PaymentForService.VATRemittanceSingleJune,
        7 => PaymentForService.VATRemittanceSingleJuly,
        8 => PaymentForService.VATRemittanceSingleAugust,
        9 => PaymentForService.VATRemittanceSingleSeptember,
        10 => PaymentForService.VATRemittanceSingleOctober,
        11 => PaymentForService.VATRemittanceSingleNovember,
        12 => PaymentForService.VATRemittanceSingleDecember,
        _ => throw new ArgumentOutOfRangeException(nameof(month), $"Invalid month number: {month}")
    };
}
