namespace Domain.Enums;

/// <summary>
/// Predefined action tags for critical audit events
/// </summary>
public static class AuditActionTags
{
    // Authentication & Authorization
    public const string USER_REGISTERED = "USER_REGISTERED";
    public const string USER_LOGIN_SUCCESS = "USER_LOGIN_SUCCESS";
    public const string USER_LOGIN_FAILED = "USER_LOGIN_FAILED";
    public const string USER_LOGOUT = "USER_LOGOUT";
    public const string PASSWORD_CHANGED = "PASSWORD_CHANGED";
    public const string PASSWORD_RESET_REQUESTED = "PASSWORD_RESET_REQUESTED";
    public const string PASSWORD_RESET_COMPLETED = "PASSWORD_RESET_COMPLETED";
    public const string EMAIL_CONFIRMED = "EMAIL_CONFIRMED";
    public const string RESENT_EMAIL_CONFIRMATION_LINK = "RESENT_EMAIL_CONFIRMATION_LINK";
    public const string ACCOUNT_LOCKED = "ACCOUNT_LOCKED";

    // Two-Factor Authentication
    public const string TWO_FA_ENABLED = "TWO_FA_ENABLED";
    public const string TWO_FA_DISABLED = "TWO_FA_DISABLED";
    public const string TWO_FA_VERIFIED = "TWO_FA_VERIFIED";
    public const string TWO_FA_FAILED = "TWO_FA_FAILED";

    // Token Management
    public const string TOKEN_REFRESHED = "TOKEN_REFRESHED";
    public const string TOKEN_REVOKED = "TOKEN_REVOKED";
    public const string INVALID_TOKEN_ATTEMPT = "INVALID_TOKEN_ATTEMPT";

    // User Management (Admin Actions)
    public const string USER_CREATED_BY_ADMIN = "USER_CREATED_BY_ADMIN";
    public const string USER_UPDATED_BY_ADMIN = "USER_UPDATED_BY_ADMIN";
    public const string USER_DELETED_BY_ADMIN = "USER_DELETED_BY_ADMIN";
    public const string USER_DEACTIVATED = "USER_DEACTIVATED";
    public const string USER_UPDATED = "USER_UPDATED";
    public const string ROLE_ASSIGNED = "ROLE_ASSIGNED";
    public const string ROLE_REMOVED = "ROLE_REMOVED";
    public const string USER_ROLE_CHANGED = "USER_ROLE_CHANGED";
    public const string USER_PERMISSIONS_CHANGED = "USER_PERMISSIONS_CHANGED";
    public const string PASSWORD_RESET_SUCCESS = "PASSWORD_RESET_SUCCESS";
    public const string PASSWORD_RESET_FAILED = "PASSWORD_RESET_FAILED";
    public const string PASSWORD_CHANGE_FAILED = "PASSWORD_CHANGE_FAILED";

    // Tax Profile Operations
    public const string TAX_PROFILE_CREATED = "TAX_PROFILE_CREATED";
    public const string TAX_PROFILE_UPDATED = "TAX_PROFILE_UPDATED";
    public const string TAX_PROFILE_DELETED = "TAX_PROFILE_DELETED";
    public const string TAX_PROFILE_VIEWED = "TAX_PROFILE_VIEWED";
    public const string TAX_PROFILE_DATA_SAVED = "TAX_PROFILE_DATA_SAVED";

    // Tax Return Operations
    public const string TAX_RETURN_CREATED = "TAX_RETURN_CREATED";
    public const string TAX_RETURN_SUBMITTED = "TAX_RETURN_SUBMITTED";
    public const string TAX_RETURN_APPROVED = "TAX_RETURN_APPROVED";
    public const string TAX_RETURN_REJECTED = "TAX_RETURN_REJECTED";
    public const string TAX_RETURN_DELETED = "TAX_RETURN_DELETED";
    public const string TAX_RETURN_UPDATED = "TAX_RETURN_UPDATED";

    // Bookkeeping Operations => Income and Expense Records
    public const string INCOME_BOOKKEEPING_ADDED = "INCOME_BOOKKEEPING_ADDED";
    public const string INCOME_BOOKKEEPING_UPDATED = "INCOME_BOOKKEEPING_UPDATED";
    public const string INCOME_BOOKKEEPING_DELETED = "INCOME_BOOKKEEPING_DELETED";
    public const string INCOME_BOOKKEEPING_RECONCILED = "INCOME_BOOKKEEPING_RECONCILED";
    public const string INCOME_BOOKKEEPING_MARKED_DEDUCTIBLE = "INCOME_BOOKKEEPING_MARKED_DEDUCTIBLE";
    public const string EXPENSE_BOOKKEEPING_ADDED = "EXPENSE_BOOKKEEPING_ADDED";
    public const string EXPENSE_BOOKKEEPING_UPDATED = "EXPENSE_BOOKKEEPING_UPDATED";
    public const string EXPENSE_BOOKKEEPING_DELETED = "EXPENSE_BOOKKEEPING_DELETED";
    public const string EXPENSE_BOOKKEEPING_RECONCILED = "EXPENSE_BOOKKEEPING_RECONCILED";
    public const string EXPENSE_BOOKKEEPING_MARKED_DEDUCTIBLE = "EXPENSE_BOOKKEEPING_MARKED_DEDUCTIBLE";
    public const string EXPENSE_ITEM_MARKED_DEDUCTIBLE = "EXPENSE_ITEM_MARKED_DEDUCTIBLE";

    public const string BANK_STATEMENT_UPLOADED = "BANK_STATEMENT_UPLOADED";
    public const string BANK_STATEMENT_DELETED = "BANK_STATEMENT_DELETED";

    // Exchange Rate Management (Admin Operations)
    public const string EXCHANGE_RATE_ADDED = "EXCHANGE_RATE_ADDED";
    public const string EXCHANGE_RATE_UPDATED = "EXCHANGE_RATE_UPDATED";
    public const string EXCHANGE_RATE_DELETED = "EXCHANGE_RATE_DELETED";
    public const string EXCHANGE_RATES_BULK_ADDED = "EXCHANGE_RATES_BULK_ADDED";

    // Tax Category Management (Admin Operations)
    public const string TAX_CATEGORY_CREATED = "TAX_CATEGORY_CREATED";
    public const string TAX_CATEGORY_UPDATED = "TAX_CATEGORY_UPDATED";
    public const string TAX_CATEGORY_DELETED = "TAX_CATEGORY_DELETED";

    // FMT Class Management (Admin Operations)
    public const string FMT_CLASS_CREATED = "FMT_CLASS_CREATED";
    public const string FMT_CLASS_UPDATED = "FMT_CLASS_UPDATED";
    public const string FMT_CLASS_DELETED = "FMT_CLASS_DELETED";

    // Coupon Code Management
    public const string COUPON_CODE_CREATED = "COUPON_CODE_CREATED";
    public const string COUPON_CODE_UPDATED = "COUPON_CODE_UPDATED";
    public const string COUPON_CODE_DEACTIVATED = "COUPON_CODE_DEACTIVATED";

    // Document Management
    public const string DOCUMENT_UPLOADED = "DOCUMENT_UPLOADED";
    public const string DOCUMENT_DOWNLOADED = "DOCUMENT_DOWNLOADED";
    public const string DOCUMENT_DELETED = "DOCUMENT_DELETED";
    public const string DOCUMENT_SHARED = "DOCUMENT_SHARED";

    // Payment & Financial
    public const string PAYMENT_INITIATED = "PAYMENT_INITIATED";
    public const string PAYMENT_COMPLETED = "PAYMENT_COMPLETED";
    public const string PAYMENT_FAILED = "PAYMENT_FAILED";
    public const string REFUND_PROCESSED = "REFUND_PROCESSED";
    public const string SUBSCRIPTION_ACTIVATED = "SUBSCRIPTION_ACTIVATED";
    public const string ADMIN_MANUAL_FULFILLMENT = "ADMIN_MANUAL_FULFILLMENT";

    // Referral & Withdrawals
    public const string REFERRAL_WITHDRAWAL_REQUESTED = "REFERRAL_WITHDRAWAL_REQUESTED";
    public const string REFERRAL_WITHDRAWAL_APPROVED = "REFERRAL_WITHDRAWAL_APPROVED";
    public const string REFERRAL_WITHDRAWAL_REJECTED = "REFERRAL_WITHDRAWAL_REJECTED";

    // Data Export/Import
    public const string DATA_EXPORTED = "DATA_EXPORTED";
    public const string DATA_IMPORTED = "DATA_IMPORTED";
    public const string BULK_OPERATION_STARTED = "BULK_OPERATION_STARTED";
    public const string BULK_OPERATION_COMPLETED = "BULK_OPERATION_COMPLETED";

    // Security Events
    public const string SUSPICIOUS_ACTIVITY_DETECTED = "SUSPICIOUS_ACTIVITY_DETECTED";
    public const string UNAUTHORIZED_ACCESS_ATTEMPT = "UNAUTHORIZED_ACCESS_ATTEMPT";
    public const string RATE_LIMIT_EXCEEDED = "RATE_LIMIT_EXCEEDED";
    public const string IP_BLOCKED = "IP_BLOCKED";

    // System Administration
    public const string SYSTEM_SETTINGS_CHANGED = "SYSTEM_SETTINGS_CHANGED";
    public const string AUDIT_LOG_VIEWED = "AUDIT_LOG_VIEWED";
    public const string REPORT_GENERATED = "REPORT_GENERATED";
}
