using Application.Interfaces;
using Microsoft.AspNetCore.DataProtection;

namespace Infrastructure.Services;

public class UserIdEncryptionService : IUserIdEncryptionService
{
    public UserIdEncryptionService(IDataProtectionProvider dataProtectionProvider)
    {
        // DataProtectionProvider kept for DI compatibility but no longer used
    }

    public string FormatUserId(Guid userId)
    {
        return userId.ToString("N").ToUpperInvariant();
    }

    public Guid UnformatUserId(string formattedUserId)
    {
        if (string.IsNullOrWhiteSpace(formattedUserId))
        {
            throw new FormatException("User ID cannot be empty");
        }

        if (Guid.TryParse(formattedUserId, out var userId))
        {
            return userId;
        }

        throw new FormatException("Invalid user ID format. The confirmation link may be corrupted.");
    }

    #region Legacy Encryption Methods (Commented Out)
    /*
    private readonly IDataProtector _protector;

    // Old constructor with encryption
    // public UserIdEncryptionService(IDataProtectionProvider dataProtectionProvider)
    // {
    //     _protector = dataProtectionProvider.CreateProtector("EmailConfirmation.UserId");
    // }

    public string Encrypt(Guid userId)
    {
        // Convert GUID to string and encrypt
        var userIdString = userId.ToString();
        var encryptedBytes = _protector.Protect(System.Text.Encoding.UTF8.GetBytes(userIdString));

        // Convert to URL-safe base64
        return Convert.ToBase64String(encryptedBytes)
        .Replace('+', '-')
        .Replace('/', '_')
        .TrimEnd('=');
    }

    public Guid Decrypt(string encryptedUserId)
    {
        try
        {
            // Convert from URL-safe base64 back to standard base64
            var base64 = encryptedUserId
                .Replace('-', '+')
                .Replace('_', '/');

            // Add padding if needed
            switch (base64.Length % 4)
            {
                case 2: base64 += "=="; break;
                case 3: base64 += "="; break;
            }

            var encryptedBytes = Convert.FromBase64String(base64);
            var decryptedBytes = _protector.Unprotect(encryptedBytes);
            var userIdString = System.Text.Encoding.UTF8.GetString(decryptedBytes);

            return Guid.Parse(userIdString);
        }
        catch (Exception ex)
        {
            throw new System.Security.Cryptography.CryptographicException(
              "Failed to decrypt user ID. This link is invalid.", ex);
        }
    }
    */
    #endregion
}
