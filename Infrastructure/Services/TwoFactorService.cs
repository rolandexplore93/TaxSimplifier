using Application.Interfaces;
using Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Identity;
using QRCoder;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Services;

public class TwoFactorService : ITwoFactorService
{
    private readonly UserManager<ApplicationIdentityUser> _userManager;

    public TwoFactorService(UserManager<ApplicationIdentityUser> userManager)
    {
        _userManager = userManager;
    }

    public string GenerateSecret()
    {
        var randomBytes = new byte[20];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(randomBytes);
        }
        return Base32Encode(randomBytes);
    }

    public string GenerateQrCodeUri(string email, string secret, string issuer = "FileMyTax")
    {
        return $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(email)}?secret={secret}&issuer={Uri.EscapeDataString(issuer)}";
    }

    public byte[] GenerateQrCodeImage(string qrCodeUri)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrCodeData = qrGenerator.CreateQrCode(qrCodeUri, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrCodeData);
        return qrCode.GetGraphic(20);
    }

    public string GenerateTwoFactorCode(string secret)
    {
        var counter = GetCurrentCounter();
        return GenerateTotp(secret, counter);
    }

    public bool ValidateTwoFactorCode(string secret, string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != 6)
            return false;

        var counter = GetCurrentCounter();

        // Check current and previous/next time windows (±30 seconds tolerance)
        for (int i = -1; i <= 1; i++)
        {
            var totp = GenerateTotp(secret, counter + i);
            if (totp == code)
                return true;
        }

        return false;
    }

    public async Task<bool> EnableTwoFactorAsync(Guid userId, string secret)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) return false;

        user.TwoFactorSecret = secret;
        user.TwoFactorSecretSetAt = DateTime.UtcNow;
        user.TwoFactorEnabled = true;

        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded;
    }

    public async Task<bool> DisableTwoFactorAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) return false;

        user.TwoFactorSecret = null;
        user.TwoFactorSecretSetAt = null;
        user.TwoFactorEnabled = false;

        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded;
    }

    public async Task<string> GetUserSecretAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        return user?.TwoFactorSecret ?? string.Empty;
    }

    #region Private Helper Methods

    private long GetCurrentCounter()
    {
        var unixTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return unixTimestamp / 30; // 30-second time step
    }

    private string GenerateTotp(string secret, long counter)
    {
        var key = Base32Decode(secret);
        var counterBytes = BitConverter.GetBytes(counter);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(counterBytes);

        using var hmac = new HMACSHA1(key);
        var hash = hmac.ComputeHash(counterBytes);

        var offset = hash[^1] & 0x0F;
        var truncatedHash = ((hash[offset] & 0x7F) << 24) |
        ((hash[offset + 1] & 0xFF) << 16) |
        ((hash[offset + 2] & 0xFF) << 8) |
        (hash[offset + 3] & 0xFF);

        var otp = truncatedHash % 1000000;
        return otp.ToString("D6");
    }

    private static string Base32Encode(byte[] data)
    {
        const string base32Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var result = new StringBuilder();

        for (int i = 0; i < data.Length; i += 5)
        {
            int byteCount = Math.Min(5, data.Length - i);
            ulong buffer = 0;

            for (int j = 0; j < byteCount; j++)
                buffer = (buffer << 8) | data[i + j];

            int bitCount = byteCount * 8;
            while (bitCount > 0)
            {
                int index = (int)((buffer >> (bitCount - 5)) & 0x1F);
                result.Append(base32Chars[index]);
                bitCount -= 5;
            }
        }

        return result.ToString();
    }

    private static byte[] Base32Decode(string encoded)
    {
        const string base32Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        encoded = encoded.ToUpperInvariant().Replace(" ", "").Replace("-", "");

        var bytes = new List<byte>();
        for (int i = 0; i < encoded.Length; i += 8)
        {
            ulong buffer = 0;
            int chars = Math.Min(8, encoded.Length - i);

            for (int j = 0; j < chars; j++)
            {
                int value = base32Chars.IndexOf(encoded[i + j]);
                if (value < 0) continue;
                buffer = (buffer << 5) | (ulong)value;
            }

            int bits = chars * 5;
            while (bits >= 8)
            {
                bytes.Add((byte)((buffer >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }

        return bytes.ToArray();
    }

    #endregion
}
