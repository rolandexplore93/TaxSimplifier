namespace Application.Interfaces;

/// <summary>
/// Provides application-level file encryption (AES-256-GCM) for files
/// stored in cloud storage. Encrypts before upload, decrypts on download.
/// Format: [4-byte magic "ENCR"][12-byte nonce][16-byte tag][ciphertext]
/// </summary>
public interface IFileEncryptionService
{
    /// <summary>
    /// Encrypts a stream using AES-256-GCM. If encryption is not configured
    /// (no key), returns the input stream unchanged.
    /// </summary>
    Task<Stream> EncryptAsync(Stream plaintextStream);

    /// <summary>
    /// Decrypts a stream if it has the AES-256-GCM magic header ("ENCR").
    /// Returns the stream unchanged if no magic header is detected (backwards
    /// compatibility with files uploaded before encryption was enabled).
    /// </summary>
    Task<Stream> DecryptAsync(Stream inputStream);
}
