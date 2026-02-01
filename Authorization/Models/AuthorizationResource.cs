namespace Authorization.Models;

/// <summary>
/// Defines the resources that can be protected by authorization
/// </summary>
public enum AuthorizationResource
{
    // User Management
    Users = 1,
    Roles = 2,
    Permissions = 3,

    // Tax Management
    TaxProfiles = 10,
    TaxReturns = 11,
    TaxDocuments = 12,
    TaxCalculations = 13,
    TaxCategory = 14,
    FMTClass = 15,
    TaxFilingCases = 16,

    // Identification
    TIN = 20,
    CAC = 21,
    NIN = 22,

    // Professional Services
    Consultations = 30,
    TaxExperts = 31,
    Referrals = 32,

    // Documents & Files
    Documents = 40,
    Uploads = 41,

    // Financial
    Payments = 50,
    Invoices = 51,
    Refunds = 52,
    ServiceIntents = 53,
    ExchangeRates = 54,
    CouponCodes = 55,

    // Reports & Analytics
    Reports = 60,
    Analytics = 61,
    AuditLogs = 62,

    // System
    Settings = 70,
    Configurations = 71,
    Waitlists = 72,

    // Dashboard
    Dashboard = 80,
    Notifications = 81,

    // Administration
    SystemAdministration = 90,
    UserManagement = 91,
    RoleManagement = 92
}
