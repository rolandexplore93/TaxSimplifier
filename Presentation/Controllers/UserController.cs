using Application.Commands.Users;
using Application.Common.Logging;
using Application.Interfaces;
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
    [ProducesResponseType(typeof(BaseResponse<GetAllUsersResult>), StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse<GetAllUsersResult>>> GetAllUsers([FromQuery] GetAllUsersQuery query)
    {
        _logger.LogInfo("Get all users request. Page: {PageNumber}, Size: {PageSize}",
            query.PageNumber, query.PageSize);

        try
        {
            var result = await _mediator.Send(query);

            return Ok(new BaseResponse<GetAllUsersResult>(
                true,
                $"Retrieved {result.Users.Count()} users out of {result.TotalCount} total",
                result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error retrieving users", ex);
            return StatusCode(500, new BaseResponse<GetAllUsersResult>(
              false,
                      "An error occurred while retrieving users",
            null));
        }
    }

    /// <summary>
    /// Get a specific user by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(BaseResponse<UserDetailsResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaseResponse<UserDetailsResult>>> GetUser(Guid id)
    {
        _logger.LogInfo("Get user request for ID: {UserId}", id);

        try
        {
            var query = new GetUserByIdQuery { UserId = id };
            var result = await _mediator.Send(query);

            if (result == null)
            {
                _logger.LogWarning("User not found: {UserId}", id);
                return NotFound(new BaseResponse<object>(
                     false,
                   $"User with ID {id} not found",
                null));
            }

            return Ok(new BaseResponse<UserDetailsResult>(
                true,
                "User retrieved successfully",
                result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error retrieving user {UserId}", ex, id);
            return StatusCode(500, new BaseResponse<UserDetailsResult>(
                false,
                "An error occurred while retrieving the user",
                null));
        }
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
    [ProducesResponseType(typeof(BaseResponse<UpdateUserResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<UpdateUserResult>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BaseResponse<UpdateUserResult>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaseResponse<UpdateUserResult>>> UpdateUser(
        Guid id,
        [FromBody] UpdateUserCommand command)
    {
        _logger.LogInfo("Update user request for ID: {UserId}", id);

        try
        {
            command.UserId = id;
            var result = await _mediator.Send(command);

            if (result.Success)
            {
                return Ok(new BaseResponse<UpdateUserResult>(true, result.Message, result));
            }

            return BadRequest(new BaseResponse<UpdateUserResult>(false, result.Message, result, result.Errors));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error updating user {UserId}", ex, id);
            return StatusCode(500, new BaseResponse<UpdateUserResult>(
                false,
                "An error occurred while updating the user",
                null));
        }
    }

    /// <summary>
    /// Deactivate/soft delete a user (Admin operation)
    /// </summary>
    /// <remarks>
    /// This performs a soft delete by marking the user as inactive.
    /// Admin users cannot be deactivated through this endpoint.
    /// </remarks>
    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(BaseResponse<DeactivateUserResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<DeactivateUserResult>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BaseResponse<DeactivateUserResult>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaseResponse<DeactivateUserResult>>> DeactivateUser(Guid id)
    {
        _logger.LogInfo("Deactivate user request for ID: {UserId}", id);

        try
        {
            var command = new DeactivateUserCommand { UserId = id };
            var result = await _mediator.Send(command);

            if (result.Success)
            {
                return Ok(new BaseResponse<DeactivateUserResult>(true, result.Message, result));
            }

            return BadRequest(new BaseResponse<DeactivateUserResult>(false, result.Message, result, result.Errors));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error deactivating user {UserId}", ex, id);
            return StatusCode(500, new BaseResponse<DeactivateUserResult>(
            false,
            "An error occurred while deactivating the user",
            null));
        }
    }
}
