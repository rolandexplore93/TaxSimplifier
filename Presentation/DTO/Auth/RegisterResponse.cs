namespace Presentation.DTO.Auth;

public class RegisterResponse
{
    public Guid UserId { get; set; }
    public string Email { get; set; }
    public string Message { get; set; }
    public bool EmailConfirmationRequired { get; set; }
}
