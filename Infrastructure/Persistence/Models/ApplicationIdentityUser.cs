using Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Persistence.Models;

public class ApplicationIdentityUser : IdentityUser<Guid>
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // 2FA Properties
    public string? TwoFactorSecret { get; set; }
    public DateTime? TwoFactorSecretSetAt { get; set; }

    // Registration tracking
    public RegistrationPath? FromPath { get; set; }
    public DateTime? TermsAgreedAt { get; set; }
    public string? RegistrationIpAddress { get; set; }

    // Email confirmation tracking
    public DateTime? LastEmailConfirmationSentAt { get; set; }
}
