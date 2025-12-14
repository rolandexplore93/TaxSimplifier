using System.ComponentModel.DataAnnotations;

namespace Presentation.DTO.Roles;

public class UpdateRoleRequest
{
    [Required]
    [MinLength(2)]
    [MaxLength(50)]
    [RegularExpression("^[a-zA-Z0-9_-]+$", ErrorMessage = "Role name can only contain letters, numbers, hyphens, and underscores")]
    public string Name { get; set; }
}
