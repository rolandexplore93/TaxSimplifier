using Application.Common.Logging;
using Application.Interfaces;
using Domain.Common;
using Domain.Enums;
using Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

public class RoleManagementService : IRoleManagementService
{
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly UserManager<ApplicationIdentityUser> _userManager;
    private readonly ILoggerManager _logger;

    public RoleManagementService(
         RoleManager<IdentityRole<Guid>> roleManager,
         UserManager<ApplicationIdentityUser> userManager,
        ILoggerManager logger)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<CreateRoleServiceResult> CreateRoleAsync(string name)
    {
        try
        {
            // Validate name doesn't match system roles
            if (Enum.TryParse<UserRole>(name, out _))
            {
                return new CreateRoleServiceResult
                {
                    Success = false,
                    Message = "Cannot create system role",
                    Errors = new List<string> { "Role name cannot match system role names (Admin, Support, Developer, Sales, TaxPayer, TaxExpertLead, TaxExpert)" }
                };
            }

            // Check if role already exists
            if (await _roleManager.RoleExistsAsync(name))
            {
                return new CreateRoleServiceResult
                {
                    Success = false,
                    Message = "Role already exists",
                    Errors = new List<string> { $"Role '{name}' already exists" }
                };
            }

            var role = new IdentityRole<Guid>
            {
                Id = UUID.CreateVersion7(),
                Name = name,
                NormalizedName = name.ToUpperInvariant()
            };

            var result = await _roleManager.CreateAsync(role);

            if (result.Succeeded)
            {
                _logger.LogInfo("Role created: {RoleName}", name);

                return new CreateRoleServiceResult
                {
                    RoleId = role.Id,
                    Name = role.Name,
                    Success = true,
                    Message = "Role created successfully"
                };
            }

            _logger.LogWarning("Failed to create role: {RoleName}. Errors: {Errors}",
            name,
                string.Join(", ", result.Errors.Select(e => e.Description)));

            return new CreateRoleServiceResult
            {
                Success = false,
                Message = "Failed to create role",
                Errors = result.Errors.Select(e => e.Description).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("Error creating role: {RoleName}", ex, name);
            return new CreateRoleServiceResult
            {
                Success = false,
                Message = "An error occurred while creating the role",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<UpdateRoleServiceResult> UpdateRoleAsync(Guid roleId, string newName)
    {
        try
        {
            var role = await _roleManager.FindByIdAsync(roleId.ToString());
            if (role == null)
            {
                return new UpdateRoleServiceResult
                {
                    Success = false,
                    Message = "Role not found",
                    Errors = new List<string> { "The specified role does not exist" }
                };
            }

            // Prevent updating system roles
            if (Enum.TryParse<UserRole>(role.Name, out _))
            {
                return new UpdateRoleServiceResult
                {
                    Success = false,
                    Message = "Cannot update system roles",
                    Errors = new List<string> { "System roles (Admin, Support, Developer, etc.) cannot be modified" }
                };
            }

            // Check if new name already exists
            var existingRole = await _roleManager.FindByNameAsync(newName);
            if (existingRole != null && existingRole.Id != role.Id)
            {
                return new UpdateRoleServiceResult
                {
                    Success = false,
                    Message = "Role name already exists",
                    Errors = new List<string> { $"Another role with name '{newName}' already exists" }
                };
            }

            var oldName = role.Name;
            role.Name = newName;
            role.NormalizedName = newName.ToUpperInvariant();

            var result = await _roleManager.UpdateAsync(role);

            if (result.Succeeded)
            {
                _logger.LogInfo("Role updated: {OldName} - {NewName}", oldName, newName);

                return new UpdateRoleServiceResult
                {
                    Success = true,
                    Message = "Role updated successfully"
                };
            }

            _logger.LogWarning("Failed to update role: {RoleId}. Errors: {Errors}",
                   roleId,
         string.Join(", ", result.Errors.Select(e => e.Description)));

            return new UpdateRoleServiceResult
            {
                Success = false,
                Message = "Failed to update role",
                Errors = result.Errors.Select(e => e.Description).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("Error updating role: {RoleId}", ex, roleId);
            return new UpdateRoleServiceResult
            {
                Success = false,
                Message = "An error occurred while updating the role",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<DeleteRoleServiceResult> DeleteRoleAsync(Guid roleId)
    {
        try
        {
            var role = await _roleManager.FindByIdAsync(roleId.ToString());
            if (role == null)
            {
                return new DeleteRoleServiceResult
                {
                    Success = false,
                    Message = "Role not found",
                    Errors = new List<string> { "The specified role does not exist" }
                };
            }

            // Prevent deleting system roles
            if (Enum.TryParse<UserRole>(role.Name, out _))
            {
                return new DeleteRoleServiceResult
                {
                    Success = false,
                    Message = "Cannot delete system roles",
                    Errors = new List<string> { "System roles (Admin, Support, Developer, etc.) cannot be deleted" }
                };
            }

            // Check if any users are assigned to this role
            var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name);
            if (usersInRole.Any())
            {
                return new DeleteRoleServiceResult
                {
                    Success = false,
                    Message = "Cannot delete role with assigned users",
                    Errors = new List<string> { $"This role has {usersInRole.Count} user(s) assigned. Remove all users before deleting the role." }
                };
            }

            var result = await _roleManager.DeleteAsync(role);

            if (result.Succeeded)
            {
                _logger.LogInfo("Role deleted: {RoleName}", role.Name);

                return new DeleteRoleServiceResult
                {
                    Success = true,
                    Message = "Role deleted successfully"
                };
            }

            _logger.LogWarning("Failed to delete role: {RoleId}. Errors: {Errors}",
      roleId,
          string.Join(", ", result.Errors.Select(e => e.Description)));

            return new DeleteRoleServiceResult
            {
                Success = false,
                Message = "Failed to delete role",
                Errors = result.Errors.Select(e => e.Description).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("Error deleting role: {RoleId}", ex, roleId);
            return new DeleteRoleServiceResult
            {
                Success = false,
                Message = "An error occurred while deleting the role",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<GetAllRolesServiceResult> GetAllRolesAsync(int pageNumber, int pageSize)
    {
        var roles = await _roleManager.Roles.ToListAsync();
        var totalCount = roles.Count;

        var roleDtos = new List<RoleServiceDto>();

        foreach (var role in roles.Skip((pageNumber - 1) * pageSize).Take(pageSize))
        {
            var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name);
            var isSystemRole = Enum.TryParse<UserRole>(role.Name, out _);

            roleDtos.Add(new RoleServiceDto
            {
                Id = role.Id,
                Name = role.Name,
                IsSystemRole = isSystemRole,
                UserCount = usersInRole.Count
            });
        }

        return new GetAllRolesServiceResult
        {
            Roles = roleDtos,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<GetRoleByIdServiceResult?> GetRoleByIdAsync(Guid roleId)
    {
        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role == null)
        {
            return null;
        }

        var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name);
        var isSystemRole = Enum.TryParse<UserRole>(role.Name, out _);

        return new GetRoleByIdServiceResult
        {
            Id = role.Id,
            Name = role.Name,
            IsSystemRole = isSystemRole,
            UserCount = usersInRole.Count
        };
    }
}
