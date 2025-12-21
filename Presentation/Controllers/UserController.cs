using Application.Commands.Users;
using Application.Common.Logging;
using Application.Common.Models;
using Application.Queries.Users;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILoggerManager _logger;

    public UserController(IMediator mediator, ILoggerManager logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Create a new user with specific role (Admin/Staff operation)
    /// </summary>
    /// <remarks>
    /// This endpoint is for creating users with roles: TaxPayer, TaxExpertLead, TaxExpert, Sales, Developer, Support.
    /// Admin role cannot be assigned through this endpoint.
    /// Public registration uses /api/auth/register which creates TaxPayer users only.
    /// </remarks>
    [HttpPost]
    [ProducesResponseType(typeof(BaseResponse<CreateUserResult>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(BaseResponse<CreateUserResult>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<CreateUserResult>>> CreateUser([FromBody] CreateUserCommand command)
    {
        _logger.LogInfo("Create user request for email: {Email}", command.Email);

        try
        {
            var result = await _mediator.Send(command);

            if (result.Success)
            {
                return CreatedAtAction(
                            nameof(GetUser),
                   new { id = result.UserId },
                        new BaseResponse<CreateUserResult>(true, result.Message, result));
            }

            return BadRequest(new BaseResponse<CreateUserResult>(false, result.Message, result, result.Errors));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error creating user", ex);
            return StatusCode(500, new BaseResponse<CreateUserResult>(
            false,
            "An error occurred while creating the user",
            null));
        }
    }

    /// <summary>
    /// Get all users with optional filtering and pagination
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(BaseResponse<IEnumerable<UserDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse<IEnumerable<UserDto>>>> GetAllUsers([FromQuery] GetAllUsersQuery query)
    {
        _logger.LogInfo("Retrieving all users");
        var result = await _mediator.Send(query);

        _logger.LogInfo("Retrieved {Count} users", result.Count());
        return Ok(new BaseResponse<IEnumerable<UserDto>>(
            true,
            $"Retrieved {result.Count()} users successfully",
            result));
    }

    /// <summary>
    /// Get a specific user by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(BaseResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaseResponse<UserDto>>> GetUser(Guid id)
    {
        var query = new GetUserByIdQuery { UserId = id };
        var result = await _mediator.Send(query);

        if (result == null)
        {
            return NotFound(new BaseResponse<object>(false, "User not found", null));
        }

        return Ok(new BaseResponse<UserDto>(true, "User retrieved successfully", result));
    }

    /// <summary>
    /// Update user details
    /// </summary>
    /// <remarks>
    /// Fields that can be updated: FirstName, LastName, PhoneNumber, Email.
    /// Email update requires re-verification.
    /// Password is updated through /api/auth/change-password.
    /// Roles are managed through /api/role/users/{userId}/roles.
    /// </remarks>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<object>>> UpdateUser(
        Guid id,
        [FromBody] UpdateUserCommand command)
    {
        command.UserId = id;
        await _mediator.Send(command);
        return Ok(new BaseResponse<object>(true, "User updated successfully", null));
    }

    /// <summary>
    /// Deactivate/soft delete a user (Admin operation)
    /// </summary>
    /// <remarks>
    /// This performs a soft delete by marking the user as inactive.
    /// Admin users cannot be deactivated through this endpoint.
    /// </remarks>
    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaseResponse<object>>> DeactivateUser(Guid id)
    {
        var command = new DeactivateUserCommand { UserId = id };
        await _mediator.Send(command);
        return Ok(new BaseResponse<object>(true, "User deactivated successfully", null));
    }
}
