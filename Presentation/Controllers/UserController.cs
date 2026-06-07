using Application.Commands.Users;
using Application.Common.Logging;
using Application.DTOs.User;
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
    public async Task<ActionResult<BaseResponse<CreateUserResult>>> CreateUser([FromBody] CreateUserCommand command)
    {
        var result = await _mediator.Send(command);

        return CreatedAtAction(
            nameof(GetUser),
            new { id = result.UserId },
            new BaseResponse<CreateUserResult>(true, "User created successfully", result));
    }

    [HttpGet]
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

    [HttpPatch("{id}")]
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
    public async Task<ActionResult<BaseResponse<object>>> DeactivateUser(Guid id)
    {
        var command = new DeactivateUserCommand { UserId = id };
        await _mediator.Send(command);
        return Ok(new BaseResponse<object>(true, "User deactivated successfully", null));
    }

    /// <summary>
    /// For TPN to create TPC accounts.
    /// </summary>
    [HttpPost("tpc/clients")]
    public async Task<ActionResult<BaseResponse<CreateTpcResult>>> CreateTpcClients([FromBody] CreateTaxPractitionerClientCommand command)
    {
        var result = await _mediator.Send(command);
        return Ok(new BaseResponse<CreateTpcResult>(true, result.Summary, result));
    }

    /// <summary>
    /// TPN to send (or resend) invitation emails to TPC clients.
    /// </summary>
    [HttpPost("tpc/clients/invite")]
    public async Task<ActionResult<BaseResponse<SendTpcInvitationResult>>> SendTpcInvitations([FromBody] SendTpcInvitationCommand command)
    {
        var result = await _mediator.Send(command);
        return Ok(new BaseResponse<SendTpcInvitationResult>(true, result.Summary, result));
    }

    /// <summary>
    /// Retrieve the list of TPC clients created by a TPN.
    /// </summary>
    [HttpGet("tpn/clients")]
    public async Task<ActionResult<BaseResponse<GetTpnClientsResult>>> GetTpnClients([FromQuery] int page = 1)
    {
        var query = new GetTpnClientsQuery { Page = page };
        var result = await _mediator.Send(query);
        return Ok(new BaseResponse<GetTpnClientsResult>(true, $"Retrieved {result.Clients.Count} client(s)", result));
    }

    /// <summary>
    /// Retrieve a TPC client detail
    /// </summary>
    [HttpGet("tpc/clients/{id}")]
    public async Task<ActionResult<BaseResponse<TPCData>>> GetTPCUserById(Guid id)
    {
        var query = new GetTPCUserByIdQuery { UserId = id };
        var result = await _mediator.Send(query);

        if (result == null)
            return NotFound(new BaseResponse<object>(false, "TPC client not found", null));

        return Ok(new BaseResponse<TPCData>(true, "TPC client retrieved successfully", result));
    }
}
