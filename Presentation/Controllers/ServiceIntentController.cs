using Application.Commands.ServiceIntents;
using Application.DTOs.User;
using Application.Queries.ServiceIntents;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ServiceIntentController : ControllerBase
{
    private readonly IMediator _mediator;

    public ServiceIntentController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Get current user's pending service intent (if any)
    /// </summary>
    /// <remarks>
    /// Returns the most recent pending service intent for the authenticated user.
    /// Used by frontend to determine if user needs to complete payment after login.
    /// Returns null data if no pending intent exists.
    /// </remarks>
    [HttpGet("pending")]
    public async Task<ActionResult<BaseResponse<GetPendingServiceIntentResult>>> GetPendingServiceIntent()
    {
        var query = new GetPendingServiceIntentQuery();
        var result = await _mediator.Send(query);

        if (result == null)
        {
            return Ok(new BaseResponse<GetPendingServiceIntentResult>(
                true,
                "No pending service intent found",
                null));
        }

        return Ok(new BaseResponse<GetPendingServiceIntentResult>(
            true,
            "Pending service intent retrieved successfully",
            result));
    }

    /// <summary>
    /// Abandon a pending service intent when user decides not to proceed with payment
    /// </summary>
    /// <remarks>
    /// PendingServiceIntentId will be null in the response since the intent is now abandoned.
    /// </remarks>
    /// <param name="serviceIntentId">The ID of the service intent to abandon</param>
    [HttpPost("{serviceIntentId}/abandon")]
    public async Task<ActionResult<BaseResponse<UserDto>>> AbandonServiceIntent(Guid serviceIntentId)
    {
        var command = new AbandonServiceIntentCommand
        {
            ServiceIntentId = serviceIntentId
        };

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<UserDto>(
            true,
            "Service intent abandoned successfully",
            result));
    }
}
