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
    /// Create a new user for specific internal operations
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(BaseResponse<CreateUserResult>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(BaseResponse<CreateUserResult>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<CreateUserResult>>> CreateUser([FromBody] CreateUserCommand command)
    {
        try
        {
            var result = await _mediator.Send(command);

            return CreatedAtAction(
                    nameof(GetUser),
                    new { id = result.UserId },
                    new BaseResponse<CreateUserResult>(true, "User created successfully", result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error creating user {Email}", ex, command.Email);
            return BadRequest(new BaseResponse<CreateUserResult>(false, "Failed to create user", null));
        }
    }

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
    /// Deactivate a user account
    /// </summary>
    // This performs a soft delete by marking the user as inactive.
    // Admin users cannot be deactivated through this endpoint.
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
