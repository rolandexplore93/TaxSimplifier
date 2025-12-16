using Application.Interfaces;
using Microsoft.AspNetCore.DataProtection;

namespace Infrastructure.Services;

/// <summary>
/// Encrypts and decrypts user IDs for email confirmation links
/// Uses ASP.NET Core Data Protection API for secure, time-limited encryption
/// </summary>
public class UserIdEncryptionService : IUserIdEncryptionService
{
    private readonly IDataProtector _protector;

    public UserIdEncryptionService(IDataProtectionProvider dataProtectionProvider)
    {
        // Create a protector specific to email confirmation
        // This ensures tokens are purpose-limited
        _protector = dataProtectionProvider.CreateProtector("EmailConfirmation.UserId");
    }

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
}
