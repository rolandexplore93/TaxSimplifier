using Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Persistence.Models;

public class ApplicationIdentityUser : IdentityUser<Guid>
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Phone number in E.164 format (e.g., "+2347012345678", "+14155552671")
    public override string? PhoneNumber { get; set; }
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
    public DateTime? LastLoginAt { get; set; }
    public Guid? CreatedBy { get; set; }
}
