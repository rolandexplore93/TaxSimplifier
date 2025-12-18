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
    [ProducesResponseType(typeof(BaseResponse<CreateRoleResult>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<CreateRoleResult>>> CreateRole([FromBody] CreateRoleCommand command)
    {
        var result = await _mediator.Send(command);

        if (result.Success)
        {
            return CreatedAtAction(
                nameof(GetRoleById),
                new { roleId = result.RoleId },
                new BaseResponse<CreateRoleResult>(true, result.Message, result));
        }

        return BadRequest(new BaseResponse<CreateRoleResult>(false, result.Message, result, result.Errors));
    }

    /// <summary>
    /// Update an existing role (Admin only, cannot update system roles)
    /// </summary>
    [HttpPut("{roleId}")]
    [ProducesResponseType(typeof(BaseResponse<UpdateRoleResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<UpdateRoleResult>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<UpdateRoleResult>>> UpdateRole(
        Guid roleId,
        [FromBody] UpdateRoleCommand command)
    {
        command.RoleId = roleId;

        var result = await _mediator.Send(command);

        if (result.Success)
        {
            return Ok(new BaseResponse<UpdateRoleResult>(true, result.Message, result));
        }

        return BadRequest(new BaseResponse<UpdateRoleResult>(false, result.Message, result, result.Errors));
    }

    /// <summary>
    /// Delete a role (Admin only, cannot delete system roles or roles with users)
    /// </summary>
    [HttpDelete("{roleId}")]
    [ProducesResponseType(typeof(BaseResponse<DeleteRoleResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<DeleteRoleResult>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<DeleteRoleResult>>> DeleteRole(Guid roleId)
    {
        var command = new DeleteRoleCommand { RoleId = roleId };
        var result = await _mediator.Send(command);

        if (result.Success)
        {
            return Ok(new BaseResponse<DeleteRoleResult>(true, result.Message, result));
        }

        return BadRequest(new BaseResponse<DeleteRoleResult>(false, result.Message, result, result.Errors));
    }

    // ========== USER ROLE MANAGEMENT ENDPOINTS ==========

    /// <summary>
    /// Assign a role to a user (Admin operation)
    /// </summary>
    [HttpPost("users/{userId}/roles")]
    [ProducesResponseType(typeof(BaseResponse<AssignUserRoleResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<AssignUserRoleResult>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<AssignUserRoleResult>>> AssignUserRole(
        Guid userId,
        [FromBody] AssignUserRoleCommand command)
    {
        command.UserId = userId;
        var result = await _mediator.Send(command);

        if (result.Success)
        {
            return Ok(new BaseResponse<AssignUserRoleResult>(true, result.Message, result));
        }

        return BadRequest(new BaseResponse<AssignUserRoleResult>(false, result.Message, result, result.Errors));
    }

    /// <summary>
    /// Remove a role from a user (Admin operation)
    /// </summary>
    [HttpDelete("users/{userId}/roles/{roleName}")]
    [ProducesResponseType(typeof(BaseResponse<RemoveUserRoleResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<RemoveUserRoleResult>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<RemoveUserRoleResult>>> RemoveUserRole(
        Guid userId,
        string roleName)
    {
        var command = new RemoveUserRoleCommand
        {
            UserId = userId,
            RoleName = roleName
        };

        var result = await _mediator.Send(command);

        if (result.Success)
        {
            return Ok(new BaseResponse<RemoveUserRoleResult>(true, result.Message, result));
        }

        return BadRequest(new BaseResponse<RemoveUserRoleResult>(false, result.Message, result, result.Errors));
    }
}