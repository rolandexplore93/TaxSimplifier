using Domain.Enums;

namespace Presentation.DTO.Auth;

public class ConfirmEmailResponse
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public RegistrationPath? FromPath { get; set; }
    public IEnumerable<string> Roles { get; set; } = new List<string>();
}
