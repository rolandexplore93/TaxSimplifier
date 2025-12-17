// REFACTORING NOTE: This file is COMMENTED OUT
// This DB model is no longer needed - we now use RefreshToken entity directly in the database
// See: Domain/Entities/RefreshToken.cs
// See: Infrastructure/Persistence/Configurations/RefreshTokenConfiguration.cs
// See: Infrastructure/Repositories/RefreshTokenRepository.cs
// You can delete this file after confirming everything works

/*
namespace Infrastructure.Persistence.Models;

public class RefreshTokenDB : IDatabaseModel<Guid>
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Token { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedByIp { get; set; }
    public DateTime? RevokedAt { get; set; }
  public string? RevokedByIp { get; set; }
    public string? ReplacedByToken { get; set; }
    public string? ReasonRevoked { get; set; }

    // Navigation property
public ApplicationIdentityUser User { get; set; }
}
*/
