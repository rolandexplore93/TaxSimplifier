namespace Application.Interfaces;

/// <summary>
/// Service for encrypting/decrypting user IDs for email confirmation links
/// Prevents exposing plain user IDs in URLs while maintaining security
/// </summary>
public interface IUserIdEncryptionService
{
    /// <summary>
    /// Encrypts a user ID for use in email confirmation links
    /// </summary>
    /// <param name="userId">The user ID to encrypt</param>
    /// <returns>URL-safe encrypted string</returns>
    string Encrypt(Guid userId);

    /// <summary>
    /// Decrypts an encrypted user ID from email confirmation link
    /// </summary>
    /// <param name="encryptedUserId">The encrypted user ID string</param>
    /// <returns>Original user ID</returns>
    /// <exception cref="System.Security.Cryptography.CryptographicException">If decryption fails</exception>
    Guid Decrypt(string encryptedUserId);
}
