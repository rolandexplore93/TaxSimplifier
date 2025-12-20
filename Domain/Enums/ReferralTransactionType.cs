namespace Domain.Enums;

/// <summary>
/// Types of referral transactions
/// </summary>
public enum ReferralTransactionType
{
    Unknown = 0,
    /// <summary>
    /// Bonus credited when referee activates their account
    /// </summary>
    ActivationBonus = 1,

    /// <summary>
    /// Bonus credited when referee subscribes to a service
    /// </summary>
    SubscriptionBonus = 2,

    /// <summary>
    /// Manual bonus credited by admin
    /// </summary>
    ManualCredit = 3,

    /// <summary>
    /// Bonus reversed/refunded
    /// </summary>
    Reversal = 4
}
