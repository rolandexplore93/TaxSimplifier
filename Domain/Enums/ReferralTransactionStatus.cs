namespace Domain.Enums;

/// <summary>
/// Status of a referral transaction
/// </summary>
public enum ReferralTransactionStatus
{
    /// <summary>
    /// Transaction created but not yet credited
    /// </summary>
    Pending = 1,

    /// <summary>
    /// Transaction credited to account
    /// </summary>
    Credited = 2,

    /// <summary>
    /// Transaction failed
    /// </summary>
    Failed = 3,

    /// <summary>
    /// Transaction was reversed/refunded
    /// </summary>
    Reversed = 4
}
