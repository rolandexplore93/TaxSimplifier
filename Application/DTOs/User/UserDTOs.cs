using System.Text.Json.Serialization;

namespace Application.DTOs.User;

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
    public Guid? PendingServiceIntentId { get; set; }
    public string? PendingServiceIntentStatus { get; set; }
    public DateTime MemberSince { get; set; }
    public DateTime? LastLogin { get; set; }
    public List<TaxProfileInfoDto> TaxProfileInfo { get; set; } = new();

    // Internal-only fields used for referral logic; excluded from API responses
    [JsonIgnore]
    public Guid? ReferredBy { get; set; }
    [JsonIgnore]
    public string? ReferralCode { get; set; }
}

public class TaxProfileInfoDto
{
    public Guid TaxFilingCaseId { get; set; }
    public string? TaxCategoryName { get; set; }
    public string InternalReferenceNo { get; set; }
    public string? NIN { get; set; }
    public string? CACRegistrationNo { get; set; }
    public string? TIN { get; set; }
    public string? Address { get; set; }
}

public class UserDtoMinimal
{
    public string AccessToken { get; set; }
    public DateTime AccessTokenExpiration { get; set; }
    public string TokenType { get; set; } = "Bearer";
}
