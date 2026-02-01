namespace Application.Interfaces;

public interface IUserIdEncryptionService
{
    /// <summary>
    /// Formats a user ID by removing dashes for use in email confirmation links
    /// Example: 019B4FDC-5777-7D88-A2D9-1F86A169D3FE -> 019B4FDC57777D88A2D91F86A169D3FE
    /// </summary>
    /// <param name="userId">The user ID to format</param>
    /// <returns>URL-safe formatted string without dashes</returns>
    string FormatUserId(Guid userId);

    /// <summary>
    /// Unformats a user ID string back to a GUID
    /// Example: 019B4FDC57777D88A2D91F86A169D3FE -> 019B4FDC-5777-7D88-A2D9-1F86A169D3FE
    /// </summary>
    /// <param name="formattedUserId">The formatted user ID string without dashes</param>
    /// <returns>Original user ID as GUID</returns>
    /// <exception cref="FormatException">If the string cannot be parsed as a GUID</exception>
    Guid UnformatUserId(string formattedUserId);

    // Legacy methods - kept for backward compatibility but no longer used
    // string Encrypt(Guid userId);
    // Guid Decrypt(string encryptedUserId);
}
