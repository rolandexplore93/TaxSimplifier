namespace Application.Settings;

public class ReferralSettings
{
    public string ReferralLinkBaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Whether to credit activation bonus to referrer when referee confirms email.
    /// If false, no bonus is given. If true, bonus amount is taken from DB (ReferralRewardTiers).
    /// </summary>
    public bool CreditActivationBonus { get; set; } = true;

    /// <summary>
    /// Minimum amount required for withdrawal (default: 1000 NGN)
    /// </summary>
    public decimal MinimumWithdrawalAmount { get; set; } = 1000m;

    /// <summary>
    /// Maximum withdrawals allowed per day per user (default: 1)
    /// </summary>
    public int MaxDailyWithdrawals { get; set; } = 1;
}
