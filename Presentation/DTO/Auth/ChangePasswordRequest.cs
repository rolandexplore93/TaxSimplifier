using System.ComponentModel.DataAnnotations;

namespace Presentation.DTO.Auth;

public class ChangePasswordRequest
{
 [Required]
    public string CurrentPassword { get; set; }

    [Required]
    [MinLength(8)]
    public string NewPassword { get; set; }

    [Required]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
    public string ConfirmNewPassword { get; set; }
}
