using Application.Common.Mappings;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Persistence.Models;

public class ApplicationIdentityUser : IdentityUser<Guid>, IMapFrom<User>
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    
    // 2FA Properties
    public string? TwoFactorSecret { get; set; }
    public DateTime? TwoFactorSecretSetAt { get; set; }
}
