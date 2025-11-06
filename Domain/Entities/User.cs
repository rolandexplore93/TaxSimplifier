namespace Domain.Entities;

public class User : BaseEntity<Guid>
{
    public string UserName { get; set; }
    public string PasswordHash { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public User(string username, string email, string passwordHash)
    {
        Id = Guid.NewGuid();
        UserName = username;
        PasswordHash = passwordHash;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateUserName(User user)
    {
        UserName = user.UserName;
    }
}
