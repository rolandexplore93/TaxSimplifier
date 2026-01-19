using Domain.Entities;
using Domain.Enums;

namespace Domain.Helpers;

public static class DomainUtil
{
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
    /// Determines the correct PaymentForService enum value based on service type
    /// For non-TaxReturns services, returns the corresponding single payment type
    /// </summary>
    public static PaymentForService GetPaymentForServiceByType(ServiceType serviceType)
    {
        return serviceType switch
        {
            ServiceType.TIN => PaymentForService.TINRegistration,
            ServiceType.NIN => PaymentForService.NINRegistration,
            ServiceType.CAC => PaymentForService.CACRegistration,
            ServiceType.Consultation => PaymentForService.TaxConsultation,
            // TaxReturns should use GetTaxReturnsPaymentForService for proper installment handling
            ServiceType.TaxReturns => PaymentForService.TaxReturnsFullPayment,
            _ => PaymentForService.TaxReturnsFullPayment
        };
    }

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
}
