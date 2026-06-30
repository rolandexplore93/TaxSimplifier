using Domain.Entities;
using Domain.Enums;

namespace Domain.Helpers;

public static class TaxFilingCaseRules
{
    /// <summary>
    /// Gating rule for TPN activating tax profile for TPC.
    /// </summary>
    public static bool IsAwaitingActivation(TaxFilingCase taxCase)
        => taxCase.Subscription != null && taxCase.Subscription.SubscriptionStatus == SubscriptionStatus.InActive;

    public static string BuildActivationPlanTitle(int count) => $"{count} Tax profile{(count == 1 ? "" : "s")} activation";
}
