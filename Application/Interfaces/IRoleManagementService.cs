namespace Application.Interfaces;

public interface IRoleManagementService
{
    Task<CreateRoleServiceResult> CreateRoleAsync(string name);
    Task<UpdateRoleServiceResult> UpdateRoleAsync(Guid roleId, string newName);
    Task<DeleteRoleServiceResult> DeleteRoleAsync(Guid roleId);
    Task<GetAllRolesServiceResult> GetAllRolesAsync(int pageNumber, int pageSize);
    Task<GetRoleByIdServiceResult?> GetRoleByIdAsync(Guid roleId);
}

public class CreateRoleServiceResult
{
    public Guid RoleId { get; set; }
    public string Name { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; }
    public List<string> Errors { get; set; } = new();
}

public class UpdateRoleServiceResult
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public List<string> Errors { get; set; } = new();
}

public class DeleteRoleServiceResult
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public List<string> Errors { get; set; } = new();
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
