namespace Application.Exceptions;

public enum ErrorCodes
{
    // System / General (1000 - 1099)
    OperationFailed = 1000,
    ValidationFailed = 1001,
    InvalidOperation = 1002,
    PrerequisiteNotMet = 1003,
    ResourceNotFound = 1004,
    InternalServerError = 1005,
    ResourceAlreadyExists = 1006,
    UnauthorizedAccess = 1007,
    InsufficientPermissions = 1008,
    ExternalServiceError = 1009,

    // Auth (2000 - 2099)
    AuthInvalidCredentials = 2000,
    AuthAccountLocked = 2001,
    Auth2FARequired = 2002,
    Auth2FAInvalidCode = 2003,
    AuthEmailNotConfirmed = 2004,
    AuthEmailConfirmationFailed = 2005,
    AuthRequiresResendConfirmationEmail = 2006,
    AuthInvalidRefreshToken = 2007,
    AuthForbidden = 2008,
    AuthUnauthorized = 2009,
    EmailAlreadyConfirmed = 2010,
    EmailConfirmationCooldown = 2011,

    // Payment (5000 - 5099)
    PaymentAmountBelowMinimum = 5000,
    FreeTrialAlreadyUsed = 5001,
    InvalidReferralCode = 5002,

    // Referral (5500 - 5599)
    DailyWithdrawalLimitExceeded = 5500,
    WithdrawalBelowMinimum = 5501,
    InsufficientBalance = 5502,

    // Media / File (7500 - 7599)
    UploadLimitExceeded = 7500,
    UnsupportedFileFormat = 7501,
    FileProcessingFailed = 7502,

    // AI / Receipt Scanning (8000 - 8099)
    ReceiptScanFailed = 8000,
    ReceiptScanTimeout = 8001,

    // Feature / Entitlement (9500 - 9599)
    FeatureNotEntitled = 9500,
    FreeTrialRestriction = 9501
}
