namespace Application.Interfaces;

public interface IRoleManagementService
{
    Task<CreateRoleServiceResult> CreateRoleAsync(string name);
    Task UpdateRoleAsync(Guid roleId, string newName);
    Task DeleteRoleAsync(Guid roleId);
    Task<GetAllRolesServiceResult> GetAllRolesAsync(int pageNumber, int pageSize);
    Task<GetRoleByIdServiceResult?> GetRoleByIdAsync(Guid roleId);
}

public class CreateRoleServiceResult
{
    public Guid RoleId { get; set; }
    public string Name { get; set; }
}

public class GetAllRolesServiceResult
{
    public List<RoleServiceDto> Roles { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
}

public class GetRoleByIdServiceResult
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public bool IsSystemRole { get; set; }
    public int UserCount { get; set; }
}

public class RoleServiceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public bool IsSystemRole { get; set; }
    public int UserCount { get; set; }
}
