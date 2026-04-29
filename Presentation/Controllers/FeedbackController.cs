using Application.Commands.Feedback;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class FeedbackController : ControllerBase
{
    private readonly IMediator _mediator;

    public FeedbackController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Submit user feedback
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<BaseResponse<object>>> SubmitFeedback(
        [FromBody] SubmitFeedbackCommand command,
        CancellationToken cancellationToken)
    {
        await _mediator.Send(command, cancellationToken);
        return Ok(new BaseResponse<object>(true, "Feedback submitted successfully", null));
    }
}
