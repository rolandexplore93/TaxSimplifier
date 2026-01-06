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
}
