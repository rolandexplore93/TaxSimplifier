using System.ComponentModel.DataAnnotations;

namespace Presentation.DTO.Auth;

public class RefreshTokenRequest
{
    [Required]
    public string RefreshToken { get; set; }
}
