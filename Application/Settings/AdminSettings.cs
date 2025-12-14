namespace Application.Settings;

public class AdminSettings
{
    public string Email { get; set; }
    public string Password { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public bool EnableSeeding { get; set; } = true;
}
