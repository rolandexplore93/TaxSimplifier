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
        if (Enum.TryParse<UserRole>(name, out _))
        {
            throw new InvalidOperationException("Role creation not successful. Contact Admin to update role list.");
        }

        if (await _roleManager.RoleExistsAsync(name))
        {
            throw new InvalidOperationException($"Role '{name}' already exists");
        }

        var role = new IdentityRole<Guid>
        {
            Id = UUID.CreateVersion7(),
            Name = name,
            NormalizedName = name.ToUpperInvariant()
        };

        var result = await _roleManager.CreateAsync(role);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to create role: {errors}");
        }

        _logger.LogInfo("Role created: {RoleName}", name);

        return new CreateRoleServiceResult
        {
            RoleId = role.Id,
            Name = role.Name
        };
    }

    public async Task UpdateRoleAsync(Guid roleId, string newName)
    {
        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role == null)
        {
            throw new InvalidOperationException("The specified role does not exist");
        }

        if (Enum.TryParse<UserRole>(role.Name, out _))
        {
            throw new InvalidOperationException("System roles cannot be modified.");
        }

        var existingRole = await _roleManager.FindByNameAsync(newName);
        if (existingRole != null && existingRole.Id != role.Id)
        {
            throw new InvalidOperationException($"Another role with name '{newName}' already exists");
        }

        var oldName = role.Name;
        role.Name = newName;
        role.NormalizedName = newName.ToUpperInvariant();

        var result = await _roleManager.UpdateAsync(role);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to update role: {errors}");
        }

        _logger.LogInfo("Role updated: {OldName} to {NewName}", oldName, newName);
    }

    public async Task DeleteRoleAsync(Guid roleId)
    {
        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role == null)
        {
            throw new InvalidOperationException("The specified role does not exist");
        }

        if (Enum.TryParse<UserRole>(role.Name, out _))
        {
            throw new InvalidOperationException("System roles cannot be deleted");
        }

        var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name);
        if (usersInRole.Any())
        {
            throw new InvalidOperationException($"This role has {usersInRole.Count} user(s) assigned. Remove all users before deleting the role.");
        }

        var result = await _roleManager.DeleteAsync(role);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to delete role: {errors}");
        }

        _logger.LogInfo("Role deleted: {RoleName}", role.Name);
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
