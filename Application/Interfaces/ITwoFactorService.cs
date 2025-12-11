namespace Application.Interfaces;

public interface ITwoFactorService
{
    string GenerateSecret();
    string GenerateQrCodeUri(string email, string secret, string issuer = "FileMyTax");
    byte[] GenerateQrCodeImage(string qrCodeUri);
    string GenerateTwoFactorCode(string secret);
    bool ValidateTwoFactorCode(string secret, string code);
    Task<bool> EnableTwoFactorAsync(Guid userId, string secret);
    Task<bool> DisableTwoFactorAsync(Guid userId);
    Task<string> GetUserSecretAsync(Guid userId);
}
