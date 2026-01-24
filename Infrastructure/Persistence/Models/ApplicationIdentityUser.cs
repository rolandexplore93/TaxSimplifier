using Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Persistence.Models;

public class ApplicationIdentityUser : IdentityUser<Guid>
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Phone number without country code or + prefix (e.g., "7012345678" for Nigerian number)
    public override string? PhoneNumber { get; set; }

    // Numeric country calling code (e.g., "234" for Nigeria, "1" for USA, "44" for UK)
    public string? CountryCode { get; set; }
    public string? TIN { get; set; }
    public string? NIN { get; set; }
    // 2FA Properties
    public string? TwoFactorSecret { get; set; }
    public DateTime? TwoFactorSecretSetAt { get; set; }

    // Registration tracking
    public RegistrationPath? FromPath { get; set; }
    public DateTime? TermsAgreedAt { get; set; }
    public string? RegistrationIpAddress { get; set; }
    public DateTime? LastEmailConfirmationSentAt { get; set; }
    public Guid? ReferredBy { get; set; }
    public string? ReferralCode { get; set; }
    public string? GetFullPhoneNumberWithPlus() => PhoneNumber is not null ? $"+{CountryCode}{PhoneNumber}" : null;
    public string? GetFullPhoneNumberWithoutPlus() => PhoneNumber is not null ? $"{CountryCode}{PhoneNumber}" : null;
}
