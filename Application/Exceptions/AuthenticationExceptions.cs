namespace Application.Exceptions;

/// <summary>
/// Thrown when user provides invalid email/password combination
/// </summary>
public class InvalidCredentialsException : Exception
{
    public InvalidCredentialsException()
        : base("Invalid email or password")
    {
    }

    public InvalidCredentialsException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Thrown when user's account is locked due to failed login attempts
/// </summary>
public class AccountLockedException : Exception
{
    public AccountLockedException()
        : base("Account locked due to multiple failed login attempts. Please try again later.")
    {
    }

    public AccountLockedException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Thrown when user tries to login without confirming their email
/// </summary>
public class EmailNotConfirmedException : Exception
{
    public EmailNotConfirmedException()
        : base("Email not confirmed. Please check your email and confirm your account.")
    {
    }

    public EmailNotConfirmedException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Thrown when two-factor authentication is required
/// </summary>
public class TwoFactorRequiredException : Exception
{
    public TwoFactorRequiredException()
        : base("Two-factor authentication required")
    {
    }

    public TwoFactorRequiredException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Thrown when refresh token is invalid or expired
/// </summary>
public class InvalidRefreshTokenException : Exception
{
    public InvalidRefreshTokenException()
        : base("Invalid or expired refresh token. Please login again.")
    {
    }

    public InvalidRefreshTokenException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Thrown when email confirmation fails (invalid token or expired)
/// </summary>
public class EmailConfirmationFailedException : Exception
{
    public EmailConfirmationFailedException()
        : base("Email confirmation failed. The link may be invalid or expired.")
    {
    }

    public EmailConfirmationFailedException(string message)
        : base(message)
    {
    }
}
