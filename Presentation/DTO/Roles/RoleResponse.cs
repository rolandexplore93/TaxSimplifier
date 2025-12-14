namespace Presentation.DTO.Roles;

public class RoleResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public bool IsSystemRole { get; set; }
    public int UserCount { get; set; }
}
