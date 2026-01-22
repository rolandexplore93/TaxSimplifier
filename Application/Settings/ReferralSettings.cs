namespace Application.Settings;

public class ReferralSettings
{
    /// <summary>
    /// Base URL for generating referral links
    /// </summary>
    public string ReferralLinkBaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Minimum amount required for withdrawal (default: 1000 NGN)
    /// </summary>
    public decimal MinimumWithdrawalAmount { get; set; } = 1000m;

    /// <summary>
    /// Maximum withdrawals allowed per day per user (default: 1)
    /// </summary>
    public int MaxDailyWithdrawals { get; set; } = 1;
}
