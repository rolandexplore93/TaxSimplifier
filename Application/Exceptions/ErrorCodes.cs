namespace Application.Exceptions;

public enum ErrorCodes
{
    // System / General (0 - 999)
    Unknown = 0,
    InternalServerError = 1000,
    ValidationFailed = 1001,
    InvalidOperation = 1002,
    PrerequisiteNotMet = 1003,

    // Auth (2000 - 2999)
    AuthUserNotFound = 2000,
    AuthInvalidCredentials = 2001,
    AuthAccountLocked = 2002,
    Auth2FARequired = 2003,
    Auth2FAInvalidCode = 2004,
    AuthEmailNotConfirmed = 2005,
    AuthEmailConfirmationFailed = 2006,
    AuthRequiresResendConfirmationEmail = 2007,
    AuthInvalidRefreshToken = 2008,
    AuthForbidden = 2009,
    AuthUnauthorized = 2010,
    EmailAlreadyConfirmed = 2011,
    EmailConfirmationCooldown = 2012,

    // User (3000 - 3499)
    UserNotFound = 3000,
    UserEmailExists = 3001,
    UserPhoneExists = 3002,
    UserCreationFailed = 3003,
    UserUpdateFailed = 3004,
    UserDeactivationFailed = 3005,
    UserIdMismatch = 3006,
    InvalidUserRole = 3007,
    PasswordChangeFailed = 3008,
    PasswordResetFailed = 3009,
    UnauthorizedAccess = 3010,
    InsufficientPermissions = 3011,

    // Role (3500 - 3999)
    RoleNotFound = 3500,
    RoleAlreadyExists = 3501,
    RoleNameExists = 3502,
    RoleCreationFailed = 3503,
    RoleCreationForbidden = 3504,
    RoleUpdateFailed = 3505,
    RoleUpdateForbidden = 3506,
    RoleDeleteFailed = 3507,
    RoleDeleteForbidden = 3508,
    RoleHasUsers = 3509,
    RoleAssignmentFailed = 3510,
    RoleRemovalFailed = 3511,

    // Tax (4000 - 4999)
    TaxCategoryNotFound = 4000,
    TaxCategoryNameExists = 4001,
    TaxCategoryHasClasses = 4002,
    TaxExpertNotFound = 4003,
    TaxFilingCaseNotFound = 4004,
    TaxFilingCaseAlreadyAssigned = 4005,
    TaxPlanForTinExists = 4006,
    TaxPlanInCategoryExists = 4007,
    TinRequired = 4008,
    InvalidAssigneeRole = 4009,
    IndividualTaxPlanExists = 4010,
    DuplicateTinForYear = 4011,
    DuplicateBusinessNameForYear = 4012,
    BusinessNameRequired = 4013,

    // Payment / Subscription (5000 - 5499)
    InvalidReferralCode = 5000,
    PaymentSessionNotFound = 5001,
    PaymentAmountBelowMinimum = 5002,
    InvalidPaymentStatus = 5003,
    SubscriptionNotFound = 5004,
    SubscriptionAlreadyExists = 5005,
    SubscriptionAlreadyPaid = 5006,
    UnsupportedSubscriptionType = 5007,
    InsufficientFulfillmentData = 5008,
    NoFulfillmentData = 5009,
    PaymentInitializationFailed = 5010,
    BillingNotFound = 5011,
    BillingStatusInvalid = 5012,
    NoBalanceRemaining = 5013,
    FreeTrialAlreadyUsed = 5014,

    // Referral (5500 - 5999)
    ReferralAccountNotFound = 5500,
    DailyWithdrawalLimitExceeded = 5501,
    WithdrawalBelowMinimum = 5502,
    InsufficientBalance = 5503,

    // Bookkeeping (6000 - 6499)
    BookkeepingNotFound = 6000,
    BookkeepingItemNotFound = 6001,

    // Bank Statement (6500 - 6999)
    BankStatementNotFound = 6500,
    BankStatementAlreadyExists = 6501,

    // FMT (7000 - 7499)
    FmtClassNotFound = 7000,

    // Media / File (7500 - 7999)
    FileNotFound = 7500,
    FileUploadFailed = 7501,
    UploadLimitExceeded = 7502,

    // Coupon (8000 - 8499)
    CouponCodeNotFound = 8000,
    CouponCodeExists = 8001,
    CouponCodeAlreadyDeactivated = 8002,
    CouponInvalid = 8003,
    CouponExpiredOrNotYetValid = 8004,
    CouponNotApplicable = 8005,
    CouponMaxUsageReached = 8006,
    CouponUsagePerUserExceeded = 8007,

    // Exchange Rate (8500 - 8999)
    ExchangeRateNotFound = 8500,
    ExchangeRateExists = 8501,

    // Service Intent (9000 - 9499)
    ServiceIntentNotFound = 9000,
    ServiceIntentAlreadyProcessed = 9001,
    InvalidServiceIntentStatus = 9002,
    ServiceTypeNotSupported = 9003,

    // Feature / Entitlement (9500 - 9999)
    FeatureNotEntitled = 9500,
    FreeTrialRestriction = 9501
}
