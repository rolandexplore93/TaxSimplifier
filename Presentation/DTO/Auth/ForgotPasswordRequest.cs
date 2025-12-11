using System.ComponentModel.DataAnnotations;

namespace Presentation.DTO.Auth;

public class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
  public string Email { get; set; }
}
