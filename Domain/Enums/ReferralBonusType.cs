namespace Domain.Enums;

public enum ReferralBonusType
{
    Unknown = 0,
    /// <summary>
    /// Bonus credited to referrer when referee activates their account
    /// </summary>
    AccountActivation = 11,
    /// <summary>
    /// Bonus credited to referrer when referee pays for a service
    /// </summary>
    TaxReturnService = 21,
    TaxReturnServiceInstallment = 22,
    CACService = 31,
    NINService = 41,
    TINService = 51,
    /// <summary>
    /// Manual bonus credited to referrer by admin
    /// </summary>
    ManualCredit = 61,
    /// <summary>
    /// Bonus reversed/refunded/removed from referrer's account
    /// </summary>
    Reversal = 71
}
