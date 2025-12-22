namespace Domain.Enums;

/// <summary>
/// Represents the path from which a user initiated their registration
/// Used to customize the dashboard experience after account activation
/// </summary>
public enum RegistrationPath
{

    Unknown = 0,
    /// <summary>
    /// Standard registration from main signup page
    /// </summary>
    Register = 1,

    /// <summary>
    /// Registration initiated from tax category selection
    /// </summary>
    TaxCategory = 2,

    /// <summary>
    /// Registration initiated from CAC (Corporate Affairs Commission) registration
    /// </summary>
    CAC = 3,

    /// <summary>
    /// Registration initiated from NIN (National Identification Number) verification
    /// </summary>
    NIN = 4,

    /// <summary>
    /// Registration initiated from TIN (Tax Identification Number) registration
    /// </summary>
    TIN = 5,

    /// <summary>
    /// Registration initiated from consultation booking
    /// </summary>
    Consultation = 6
}
