using System.ComponentModel.DataAnnotations;

namespace Presentation.DTO.Auth;

public class ConfirmEmailRequest
{
    [Required]
    public string UserId { get; set; }

    [Required]
    public string Token { get; set; }
}
