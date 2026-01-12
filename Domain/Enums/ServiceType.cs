namespace Domain.Enums;

/// <summary>
/// Types of services that can trigger referral rewards
/// </summary>
public enum ServiceType
{
    /// <summary>
    /// Account activation bonus
    /// </summary>
    Activation = 0,

    /// <summary>
    /// Tax Returns filing service
    /// </summary>
    TaxReturns = 1,

    /// <summary>
    /// Tax Identification Number (TIN) service
    /// </summary>
    TIN = 2,

    /// <summary>
    /// Corporate Affairs Commission (CAC) registration
    /// </summary>
    CAC = 3,

    /// <summary>
    /// National Identification Number (NIN) service
    /// </summary>
    NIN = 4,

    /// <summary>
    /// Tax consultation service
    /// </summary>
    Consultation = 5,

    /// <summary>
    /// Trademarking service
    /// </summary>
    Trademarking = 6

}
