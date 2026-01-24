namespace Domain.Enums;

/// <summary>
/// Types of referral bonuses
/// </summary>
public enum ReferralBonusType
{
    Unknown = 0,
    /// <summary>
    /// Bonus credited to referrer when referee activates their account
    /// </summary>
    ActivationBonus = 1,

    /// <summary>
    /// Bonus credited to referrer when referee subscribes to a service
    /// </summary>
    SubscriptionBonus = 2,

    /// <summary>
    /// Manual bonus credited to referrer by admin
    /// </summary>
    ManualCredit = 3,

    /// <summary>
    /// Bonus reversed/refunded/removed from referrer's account
    /// </summary>
    Reversal = 4
}
