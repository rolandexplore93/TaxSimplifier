namespace Application.Common.Models;

/// <summary>
/// Common DTO for user data across all operations
/// </summary>
public class UserDto
{
    public Guid UserId { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string? PhoneNumber { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool PhoneNumberConfirmed { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public string? FromPath { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = new List<string>();
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
    public int TotalTaxReturnsSubscriptions { get; set; }
    public string? TIN { get; set; }
    public string? NIN { get; set; }
    public Guid? PendingServiceIntentId { get; set; }
}

public class UserDtoMinimal
{
    //public Guid UserId { get; set; }
    //public string FirstName { get; set; }
    //public string LastName { get; set; }
    //public string Email { get; set; }
    //public string? FromPath { get; set; }
    //public IReadOnlyList<string> Roles { get; set; } = new List<string>();
    public string AccessToken { get; set; }
    public DateTime AccessTokenExpiration { get; set; }
    public string TokenType { get; set; } = "Bearer";
}
