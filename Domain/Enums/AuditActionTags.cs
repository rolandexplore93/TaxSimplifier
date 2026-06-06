namespace Domain.Enums;

/// <summary>
/// Predefined action tags for critical audit events.
/// Add new tags only when the corresponding audit call is implemented.
/// </summary>
public static class AuditActionTags
{
    // Authentication & Authorization
    public const string USER_REGISTERED = "USER_REGISTERED";
    public const string USER_LOGIN_SUCCESS = "USER_LOGIN_SUCCESS";
    public const string USER_LOGIN_FAILED = "USER_LOGIN_FAILED";
    public const string USER_LOGOUT = "USER_LOGOUT";
    public const string PASSWORD_CHANGED = "PASSWORD_CHANGED";
    public const string PASSWORD_RESET_SUCCESS = "PASSWORD_RESET_SUCCESS";
    public const string PASSWORD_SET_SUCCESS = "PASSWORD_SET_SUCCESS";
    public const string EMAIL_CONFIRMED = "EMAIL_CONFIRMED";
    public const string RESENT_EMAIL_CONFIRMATION_LINK = "RESENT_EMAIL_CONFIRMATION_LINK";

    // User Management
    public const string USER_CREATED = "USER_CREATED";
    public const string USER_PROFILE_UPDATED = "USER_PROFILE_UPDATED";
    public const string USER_DEACTIVATED = "USER_DEACTIVATED";
    public const string ROLE_ASSIGNED = "ROLE_ASSIGNED";
    public const string ROLE_REMOVED = "ROLE_REMOVED";
    public const string TPC_CLIENTS_CREATED = "TPC_CLIENTS_CREATED";
    public const string TPC_INVITATION_SENT = "TPC_INVITATION_SENT";

    // Two-Factor Authentication
    public const string TWO_FA_ENABLED = "TWO_FA_ENABLED";
    public const string TWO_FA_DISABLED = "TWO_FA_DISABLED";

    // Tax Returns
    public const string TAX_RETURNS_DATA_SAVED = "TAX_RETURNS_DATA_SAVED";
    public const string TAX_FILING_CASE_UPDATED = "TAX_FILING_CASE_UPDATED";
    public const string TAX_FILING_CASE_ASSIGNED = "TAX_FILING_CASE_ASSIGNED";
    public const string TAX_FILING_CASE_REASSIGNED = "TAX_FILING_CASE_REASSIGNED";
    public const string VAT_REMITTANCE_STATUS_UPDATED = "VAT_REMITTANCE_STATUS_UPDATED";

    // Bookkeeping
    public const string INCOME_ADDED = "INCOME_ADDED";
    public const string INCOME_UPDATED = "INCOME_UPDATED";
    public const string INCOME_DELETED = "INCOME_DELETED";
    public const string INCOME_RECONCILED = "INCOME_RECONCILED";
    public const string EXPENSE_ADDED = "EXPENSE_ADDED";
    public const string EXPENSE_UPDATED = "EXPENSE_UPDATED";
    public const string EXPENSE_DELETED = "EXPENSE_DELETED";
    public const string EXPENSE_RECONCILED = "EXPENSE_RECONCILED";
    public const string EXPENSE_ITEM_MARKED_DEDUCTIBLE = "EXPENSE_ITEM_MARKED_DEDUCTIBLE";
    public const string BANK_STATEMENT_UPLOADED = "BANK_STATEMENT_UPLOADED";
    public const string BANK_STATEMENT_DELETED = "BANK_STATEMENT_DELETED";

    // Exchange Rate Management (internal)
    public const string EXCHANGE_RATE_ADDED = "EXCHANGE_RATE_ADDED";
    public const string EXCHANGE_RATE_UPDATED = "EXCHANGE_RATE_UPDATED";
    public const string EXCHANGE_RATES_BULK_ADDED = "EXCHANGE_RATES_BULK_ADDED";

    // Tax Category Management (internal)
    public const string TAX_CATEGORY_CREATED = "TAX_CATEGORY_CREATED";
    public const string TAX_CATEGORY_UPDATED = "TAX_CATEGORY_UPDATED";
    public const string TAX_CATEGORY_DELETED = "TAX_CATEGORY_DELETED";

    // FMT Class Management (internal)
    public const string FMT_CLASS_CREATED = "FMT_CLASS_CREATED";
    public const string FMT_CLASS_UPDATED = "FMT_CLASS_UPDATED";
    public const string FMT_CLASS_DELETED = "FMT_CLASS_DELETED";

    // Coupon Code Management
    public const string COUPON_CODE_CREATED = "COUPON_CODE_CREATED";
    public const string COUPON_CODE_UPDATED = "COUPON_CODE_UPDATED";
    public const string COUPON_CODE_DEACTIVATED = "COUPON_CODE_DEACTIVATED";

    // Document Management
    public const string DOCUMENT_UPLOADED = "DOCUMENT_UPLOADED";
    public const string DOCUMENT_DELETED = "DOCUMENT_DELETED";
    public const string FILE_DOWNLOAD_URL_GENERATED = "FILE_DOWNLOAD_URL_GENERATED";
    public const string FILE_DOWNLOADED = "FILE_DOWNLOADED";

    // Payment & Financial
    public const string PAYMENT_INITIATED = "PAYMENT_INITIATED";
    public const string PAYMENT_COMPLETED = "PAYMENT_COMPLETED";
    public const string SUBSCRIPTION_ACTIVATED = "SUBSCRIPTION_ACTIVATED";
    public const string ADMIN_MANUAL_FULFILLMENT = "ADMIN_MANUAL_FULFILLMENT";

    // Referral & Withdrawals
    public const string REFERRAL_WITHDRAWAL_REQUESTED = "REFERRAL_WITHDRAWAL_REQUESTED";

    // Admin Operations
    public const string TEST_USERS_PURGED = "TEST_USERS_PURGED";

    // Feature Entitlement Management (internal)
    public const string FEATURE_ENTITLEMENT_LIMIT_UPDATED = "FEATURE_ENTITLEMENT_LIMIT_UPDATED";
    public const string FEATURE_ENTITLEMENT_LIMIT_BULK_UPDATED = "FEATURE_ENTITLEMENT_LIMIT_BULK_UPDATED";
    public const string FEATURE_ENTITLEMENT_BACKFILL_COMPLETED = "FEATURE_ENTITLEMENT_BACKFILL_COMPLETED";
    public const string FEATURE_ENTITLEMENT_SYNC_COMPLETED = "FEATURE_ENTITLEMENT_SYNC_COMPLETED";
}
