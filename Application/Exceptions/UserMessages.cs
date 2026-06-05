namespace Application.Exceptions;

/// <summary>
/// Centralized user-facing error messages for consistent API responses.
/// </summary>
public static class UserMessages
{
    // Authentication
    public const string Unauthenticated = "Please login to perform this action";

    // Authorization
    public const string Forbidden = "You do not have permission to access this resource";
    public const string AccessDenied = "Access denied. You do not have permission to access this resource";
    public const string ActionNotAllowed = "Sorry! You do not have permission to perform this action. Contact support if you believe this is an error.";

    // Not Found — Common Resources
    public const string NotFound = "Requested resource was not found";
    public const string TaxFilingCaseNotFound = "Tax filing case not found";
    public const string BookkeepingRecordNotFound = "Bookkeeping record not found";
    public const string SubscriptionNotFound = "Subscription not found";
    public const string TaxCategoryNotFound = "Tax category not found";
    public const string FMTClassNotFound = "FMT Class not found";
    public const string ServiceIntentNotFound = "Service intent not found";
    public const string BankStatementNotFound = "Bank statement not found";
    public const string CouponCodeNotFound = "Coupon code not found";
    public const string PaymentSessionNotFound = "Payment session not found";
    public const string UserNotFound = "User account not found";
    public const string TpnNotFound = "Tax Expert/Practitioner account not found";
    public const string FileNotFound = "File not found";
    public const string ExchangeRateNotFound = "Exchange rate not found";

    // Unauthorized Access — Resource-Specific
    public const string UnauthorizedServiceIntentAccess = "Unauthorized access to service intent";

    // Invalid Pricing
    public const string InvalidPricingPlan = "Invalid pricing plan";
    public const string InvalidPricingPlanSelected = "Invalid pricing plan selected";

    public const string ResourceNotEnabled = "This resource is not enabled for your account. Please contact support.";
}
