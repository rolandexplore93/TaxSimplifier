using Application.Common.Logging;
using Application.Exceptions;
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
        if (!Enum.TryParse<UserRole>(name, out _))
        {
            throw new DomainException(
                userMessage: "You cannot create this role. Please contact support for assistance.",
                logMessage: $"Attempted to create system role: {name}",
                errorCode: ErrorCodes.InsufficientPermissions,
                statusCode: 403);
        }

        if (await _roleManager.RoleExistsAsync(name))
        {
            throw new DomainException(
                userMessage: $"Role '{name}' already exists",
                logMessage: $"Role creation failed. Role '{name}' already exists",
                errorCode: ErrorCodes.ResourceAlreadyExists,
                statusCode: 409);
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
            throw new DomainException(
                userMessage: "Failed to create role. Please try again",
                logMessage: $"Role creation failed for '{name}'. Identity errors: {errors}",
                errorCode: ErrorCodes.OperationFailed,
                statusCode: 500);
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
            throw new DomainException(
                userMessage: "Unable to update role. Role not found",
                logMessage: $"Role update attempted for non-existent role: {roleId}",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: 404);
        }

        if (Enum.TryParse<UserRole>(role.Name, out _))
        {
            throw new DomainException(
                userMessage: "Cannot modify system roles",
                logMessage: $"Attempted to update system role: {role.Name}",
                errorCode: ErrorCodes.InsufficientPermissions,
                statusCode: 403);
        }

        var existingRole = await _roleManager.FindByNameAsync(newName);
        if (existingRole != null && existingRole.Id != role.Id)
        {
            throw new DomainException(
                userMessage: $"Another role with name '{newName}' already exists",
                logMessage: $"Role update failed. Name '{newName}' already in use",
                errorCode: ErrorCodes.ResourceAlreadyExists,
                statusCode: 409);
        }

        var oldName = role.Name;
        role.Name = newName;
        role.NormalizedName = newName.ToUpperInvariant();

        var result = await _roleManager.UpdateAsync(role);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Failed to update role. Please try again",
                logMessage: $"Role update failed for '{oldName}'. Identity errors: {errors}",
                errorCode: ErrorCodes.OperationFailed,
                statusCode: 500);
        }

        _logger.LogInfo("Role updated: {OldName} to {NewName}", oldName, newName);
    }

    public async Task DeleteRoleAsync(Guid roleId)
    {
        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role == null)
        {
            throw new DomainException(
                userMessage: "Unable to delete role. Role not found",
                logMessage: $"Role deletion attempted for non-existent role: {roleId}",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: 404);
        }

        if (Enum.TryParse<UserRole>(role.Name, out _))
        {
            throw new DomainException(
                userMessage: "Cannot delete system roles",
                logMessage: $"Attempted to delete system role: {role.Name}",
                errorCode: ErrorCodes.InsufficientPermissions,
                statusCode: 403);
        }

        var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name);
        if (usersInRole.Any())
        {
            throw new DomainException(
                userMessage: $"Cannot delete role. {usersInRole.Count} user(s) are assigned to this role. Remove all users first",
                logMessage: $"Role deletion failed. Role '{role.Name}' has {usersInRole.Count} users",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: 409);
        }

        var result = await _roleManager.DeleteAsync(role);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new DomainException(
                userMessage: "Failed to delete role. Please try again",
                logMessage: $"Role deletion failed for '{role.Name}'. Identity errors: {errors}",
                errorCode: ErrorCodes.OperationFailed);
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
