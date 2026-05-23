namespace Domain.Enums;

public enum SubscriptionStatus
{
    Active,
    FreeTrial,
    Pause,
    Expired,
    Paused_FreeTrialExpired,
    Paused_PaymentDue,
    Paused_PlanUpgradeRequired,
    Terminated_NoInstallmentPaymentMade,
    Terminated_NoUpgradingPaymentMade,
    Terminated
}
