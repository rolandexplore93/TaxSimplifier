namespace Domain.Enums;

/// <summary>
/// Status of a referral transaction
/// </summary>
public enum ReferralTransactionStatus
{
    /// <summary>
    /// Transaction created but not yet processed
    /// </summary>
    Pending = 1,

    /// <summary>
    /// Transaction processed and credited to account
    /// </summary>
    Credited = 2,

    /// <summary>
    /// Transaction processing failed
    /// </summary>
    Failed = 3,

    /// <summary>
    /// Transaction was reversed/refunded
    /// </summary>
    Reversed = 4,

    /// <summary>
    /// Transaction is being processed
    /// </summary>
    //Processing = 5
}
