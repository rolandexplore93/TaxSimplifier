using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace Infrastructure.Services.Security;

/// <summary>
/// AES-256-GCM file encryption service. Encrypts files before cloud upload
/// and decrypts on download through the proxy. Uses a magic header for
/// backwards compatibility with unencrypted legacy files.
/// </summary>
public class AesFileEncryptionService : IFileEncryptionService
{
    private static readonly byte[] MagicHeader = "ENCR"u8.ToArray();
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly byte[]? _key;
    private readonly ILoggerManager _logger;

    public AesFileEncryptionService(
        IOptions<CloudStorageSettings> settings,
        ILoggerManager logger)
    {
        _logger = logger;
        var keyString = settings.Value.FileEncryptionKey;

        if (!string.IsNullOrEmpty(keyString))
        {
            _key = Convert.FromBase64String(keyString);
            if (_key.Length != 32)
                throw new InvalidOperationException("FileEncryptionKey must be exactly 32 bytes (256 bits) when Base64-decoded.");
        }
    }

    public async Task<Stream> EncryptAsync(Stream plaintextStream)
    {
        if (_key == null)
            return plaintextStream;

        var plaintext = await ReadStreamBytesAsync(plaintextStream);
        var encrypted = EncryptBytes(plaintext);

        _logger.LogInfo("File encrypted: {PlaintextSize} → {EncryptedSize} bytes", plaintext.Length, encrypted.Length);

        return new MemoryStream(encrypted);
    }

    public async Task<Stream> DecryptAsync(Stream inputStream)
    {
        var data = await ReadStreamBytesAsync(inputStream);

        // Check for magic header — if absent, file is unencrypted (legacy)
        if (!HasMagicHeader(data))
            return new MemoryStream(data);

        if (_key == null)
            throw new InvalidOperationException("File is encrypted but FileEncryptionKey is not configured. Cannot decrypt.");

        var plaintext = DecryptBytes(data);

        _logger.LogInfo("File decrypted: {EncryptedSize} → {PlaintextSize} bytes", data.Length, plaintext.Length);

        return new MemoryStream(plaintext);
    }

    private static bool HasMagicHeader(byte[] data)
    {
        if (data.Length < MagicHeader.Length)
            return false;

        return data.AsSpan(0, MagicHeader.Length).SequenceEqual(MagicHeader);
    }

    private byte[] EncryptBytes(byte[] plaintext)
    {
        var nonce = new byte[NonceSize];
        RandomNumberGenerator.Fill(nonce);

        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSize];

        using var aesGcm = new AesGcm(_key!, TagSize);
        aesGcm.Encrypt(nonce, plaintext, ciphertext, tag);

        // Format: [ENCR][nonce][tag][ciphertext]
        var result = new byte[MagicHeader.Length + NonceSize + TagSize + ciphertext.Length];
        MagicHeader.CopyTo(result, 0);
        nonce.CopyTo(result, MagicHeader.Length);
        tag.CopyTo(result, MagicHeader.Length + NonceSize);
        ciphertext.CopyTo(result, MagicHeader.Length + NonceSize + TagSize);

        return result;
    }

    private byte[] DecryptBytes(byte[] data)
    {
        var offset = MagicHeader.Length;
        var nonce = data.AsSpan(offset, NonceSize);
        offset += NonceSize;
        var tag = data.AsSpan(offset, TagSize);
        offset += TagSize;
        var ciphertext = data.AsSpan(offset);

        var plaintext = new byte[ciphertext.Length];

        using var aesGcm = new AesGcm(_key!, TagSize);
        aesGcm.Decrypt(nonce, ciphertext, tag, plaintext);

        return plaintext;
    }

    private static async Task<byte[]> ReadStreamBytesAsync(Stream stream)
    {
        if (stream.CanSeek)
            stream.Position = 0;

        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream);
        return memoryStream.ToArray();
    }
}
