using Application.Commands.Waitlists;
using Application.Common.Logging;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;
using Presentation.DTO.Waitlists;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WaitlistController : ControllerBase
{
    private readonly ILogger<WaitlistController> _logger;
    private readonly IMapper _mapper;
    private readonly IMediator _mediator;
    private readonly ILoggerManager _loggerManager;

    public WaitlistController(
      ILogger<WaitlistController> logger,
        IMapper mapper,
        IMediator mediator,
        ILoggerManager loggerManager)
    {
        _logger = logger;
        _mapper = mapper;
        _mediator = mediator;
        _loggerManager = loggerManager;
    }

    [HttpPost("join")]
    public async Task<ActionResult<BaseResponse<object>>> CreateWaitlist([FromBody] CreateWaitlistRequest request)
    {
        var command = _mapper.Map<CreateWaitlistCommand>(request);
        var isSuccess = await _mediator.Send(command);
        var response = new BaseResponse<object>(
            isSuccess,
        isSuccess ? "Thank you for joining our waitlist. We will be in touch!" : "Unable to add email to waitlist. Please contact support.",
            null);
        return Ok(response);
    }

    /// <summary>
    /// Bulk add waitlist entries (Internal use only - for migrating from Supabase)
    /// </summary>
    /// <param name="request">Bulk waitlist request containing multiple entries</param>
    /// <returns>Result summary with success/failure counts</returns>
    [HttpPost("add-bulk")]
    public async Task<ActionResult<BaseResponse<CreateBulkWaitlistResult>>> CreateBulkWaitlist([FromBody] CreateBulkWaitlistRequest request)
    {
        _loggerManager.LogInfo( "Starting bulk waitlist import. Total entries: {TotalEntries}", request.Entries.Count);

    try
    {
        var command = _mapper.Map<CreateBulkWaitlistCommand>(request);
        var result = await _mediator.Send(command);

          _loggerManager.LogInfo("Bulk waitlist import completed. Total: {Total}, Success: {Success}, Failed: {Failed}", result.TotalCount, result.SuccessCount, result.FailedCount);

            if (result.FailedCount > 0)
            {
              _loggerManager.LogWarning( "Bulk import had {FailedCount} failures. Failed emails: {FailedEmails}", result.FailedCount,  string.Join(", ", result.FailedEmails));
            }

            var success = result.SuccessCount > 0;
            var message = result.FailedCount == 0
                ? $"Successfully added all {result.SuccessCount} waitlist entries."
                : $"Added {result.SuccessCount} of {result.TotalCount} entries. {result.FailedCount} failed.";

            var response = new BaseResponse<CreateBulkWaitlistResult>(success, message, result);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Bulk waitlist import failed", ex);
            var response = new BaseResponse<CreateBulkWaitlistResult>(false, "An error occurred during bulk import. Please contact support.", null);
            return StatusCode(500, response);
        }
    }

    //[HttpGet("retrieve")]
    //public async Task<ActionResult<BaseResponse<List<WaitlistResponse>>>> RetrieveWaitlist()
    //{
    //    var waitlistResponses = await _mediator.Send(new RetrieveWaitlistQuery());
    // var response = new BaseResponse<List<WaitlistResponse>>(true, "Waitlist retrieved successfully.", waitlistResponses);
    //    return Ok(response);
    //}
}
