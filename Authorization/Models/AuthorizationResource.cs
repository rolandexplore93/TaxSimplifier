namespace Authorization.Models;

/// <summary>
/// Defines the resources that can be protected by authorization
/// </summary>
public enum AuthorizationResource
{
    // System & User Management
    Admin = 777,
    Users = 1,
    Roles = 2,
    TaxCategory = 3,
    FMTClass = 4,
    Waitlists = 5,

    // Tax Management
    TaxReturns = 50,
    VATRecords = 51,
    TPC = 52,

    // Documents & Files
    Documents = 80,
    BankStatements = 81,

    // Entitlements
    FeatureEntitlements = 90,

    // Financial
    Payments = 100,
    ServiceIntents = 101,
    CouponCodes = 102,
    Referrals = 103,
    ExchangeRates = 104,

    // User Engagement
    Feedback = 110

}
