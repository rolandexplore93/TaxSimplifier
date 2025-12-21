using Application.Commands.Roles;
using Application.Queries.Roles;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RoleController : ControllerBase
{
    private readonly IMediator _mediator;

    public RoleController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Get all roles (Admin only)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(BaseResponse<GetAllRolesResult>), StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse<GetAllRolesResult>>> GetAllRoles(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = new GetAllRolesQuery
        {
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var result = await _mediator.Send(query);
        return Ok(new BaseResponse<GetAllRolesResult>(true, "Roles retrieved successfully", result));
    }

    /// <summary>
    /// Get role by ID (Admin only)
    /// </summary>
    [HttpGet("{roleId}")]
    [ProducesResponseType(typeof(BaseResponse<GetRoleByIdResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaseResponse<GetRoleByIdResult>>> GetRoleById(Guid roleId)
    {
        var query = new GetRoleByIdQuery { RoleId = roleId };
        var result = await _mediator.Send(query);

        if (result == null)
        {
            return NotFound(new BaseResponse<object>(false, "Role not found", null));
        }

        return Ok(new BaseResponse<GetRoleByIdResult>(true, "Role retrieved successfully", result));
    }

    /// <summary>
    /// Create a new role (Admin only)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(BaseResponse<CreateRoleResult>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<CreateRoleResult>>> CreateRole([FromBody] CreateRoleCommand command)
    {
        var result = await _mediator.Send(command);

        return CreatedAtAction(
            nameof(GetRoleById),
            new { roleId = result.RoleId },
            new BaseResponse<CreateRoleResult>(true, "Role created successfully", result));
    }

    /// <summary>
    /// Update an existing role (Admin only, cannot update system roles)
    /// </summary>
    [HttpPut("{roleId}")]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<object>>> UpdateRole(
        Guid roleId,
        [FromBody] UpdateRoleCommand command)
    {
        command.RoleId = roleId;
        await _mediator.Send(command);
        return Ok(new BaseResponse<object>(true, "Role updated successfully", null));
    }

    /// <summary>
    /// Delete a role (Admin only, cannot delete system roles or roles with users)
    /// </summary>
    [HttpDelete("{roleId}")]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<object>>> DeleteRole(Guid roleId)
    {
        var command = new DeleteRoleCommand { RoleId = roleId };
        await _mediator.Send(command);
        return Ok(new BaseResponse<object>(true, "Role deleted successfully", null));
    }

    // ========== USER ROLE MANAGEMENT ENDPOINTS ==========

    /// <summary>
    /// Assign a role to a user (Admin operation)
    /// </summary>
    [HttpPost("users/{userId}/roles")]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<object>>> AssignUserRole(
        Guid userId,
        [FromBody] AssignUserRoleCommand command)
    {
        command.UserId = userId;
        await _mediator.Send(command);
        return Ok(new BaseResponse<object>(true, "Role assigned successfully", null));
    }

    /// <summary>
    /// Remove a role from a user (Admin operation)
    /// </summary>
    [HttpDelete("users/{userId}/roles/{roleName}")]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<object>>> RemoveUserRole(
        Guid userId,
        string roleName)
    {
        var command = new RemoveUserRoleCommand
        {
            UserId = userId,
            RoleName = roleName
        };

        await _mediator.Send(command);
        return Ok(new BaseResponse<object>(true, "Role removed successfully", null));
    }
}