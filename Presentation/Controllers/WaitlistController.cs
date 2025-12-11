using Application.Commands.Waitlists;
using Application.Common.Logging;
using Application.Queries.Waitlists;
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

    /// <summary>
    /// Join the waitlist
    /// </summary>
    /// <param name="request">Email to add to waitlist</param>
    /// <returns>Success confirmation</returns>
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
    /// Get all waitlist entries with optional filtering and pagination
    /// </summary>
    /// <param name="request">Filter and pagination parameters</param>
    /// <returns>Paginated list of waitlist entries</returns>
    [HttpGet]
    public async Task<ActionResult<BaseResponse<GetWaitlistsResponse>>> GetWaitlists([FromQuery] GetWaitlistsRequest request)
    {
        _loggerManager.LogInfo(
            "Retrieving waitlists. Page: {PageNumber}, Size: {PageSize}, EmailFilter: {EmailFilter}",
            request.PageNumber,
            request.PageSize,
            request.EmailFilter ?? "None");

        try
        {
            var query = _mapper.Map<GetWaitlistsQuery>(request);
            var result = await _mediator.Send(query);

            var waitlistResponses = _mapper.Map<List<WaitlistResponse>>(result.Waitlists);

           var response = new GetWaitlistsResponse
           {
                Waitlists = waitlistResponses,
                Pagination = PaginationMetadata.FromQueryResult(result)
           };

            _loggerManager.LogInfo(
                "Retrieved {Count} waitlists out of {TotalCount} total",
                waitlistResponses.Count,
                result.TotalCount);

            var baseResponse = new BaseResponse<GetWaitlistsResponse>(
                true,
                $"Retrieved {waitlistResponses.Count} waitlist entries.",
                response);

            return Ok(baseResponse);
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Failed to retrieve waitlists", ex);
            var response = new BaseResponse<GetWaitlistsResponse>(
                    false,
                    "An error occurred while retrieving waitlists. Please contact support.",
                    null);
            return StatusCode(500, response);
        }
    }

    /// <summary>
    /// Get a single waitlist entry by ID
    /// </summary>
    /// <param name="id">Waitlist entry ID</param>
    /// <returns>Waitlist entry details</returns>
    [HttpGet("{id}")]
    public async Task<ActionResult<BaseResponse<WaitlistResponse>>> GetWaitlist(int id)
    {
        _loggerManager.LogInfo("Retrieving waitlist entry with ID: {Id}", id);

        try
        {
            var query = new GetWaitlistByIdQuery { Id = id };
            var waitlist = await _mediator.Send(query);

            if (waitlist == null)
            {
                _loggerManager.LogWarning("Waitlist entry with ID {Id} not found", id);
                var notFoundResponse = new BaseResponse<WaitlistResponse>(
                    false,
                    $"Waitlist entry with ID {id} not found.",
                    null);
                return NotFound(notFoundResponse);
            }

            var waitlistResponse = _mapper.Map<WaitlistResponse>(waitlist);

            _loggerManager.LogInfo("Successfully retrieved waitlist entry with ID: {Id}", id);

             var response = new BaseResponse<WaitlistResponse>(
                true,
                "Waitlist entry retrieved successfully.",
                waitlistResponse);

             return Ok(response);
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Failed to retrieve waitlist entry with ID {Id}", ex, id);
            var response = new BaseResponse<WaitlistResponse>(
                false,
                "An error occurred while retrieving the waitlist entry. Please contact support.",
                null);
            return StatusCode(500, response);
        }
    }

    /// <summary>
    /// Bulk add waitlist entries (Internal use only - for migrating from Supabase)
    /// </summary>
    /// <param name="request">Bulk waitlist request containing multiple entries</param>
    /// <returns>Result summary with success/failure counts</returns>
    [HttpPost("add-bulk")]
    public async Task<ActionResult<BaseResponse<CreateBulkWaitlistResult>>> CreateBulkWaitlist([FromBody] CreateBulkWaitlistRequest request)
    {
        _loggerManager.LogInfo("Starting bulk waitlist import. Total entries: {TotalEntries}", request.Entries.Count);

        try
        {
            var command = _mapper.Map<CreateBulkWaitlistCommand>(request);
            var result = await _mediator.Send(command);

           _loggerManager.LogInfo(
                    "Bulk waitlist import completed. Total: {Total}, Success: {Success}, Failed: {Failed}",
                    result.TotalCount,
                    result.SuccessCount,
                    result.FailedCount);

            if (result.FailedCount > 0)
            {
                _loggerManager.LogWarning(
                    "Bulk import had {FailedCount} failures. Failed emails: {FailedEmails}",
                    result.FailedCount,
                    string.Join(", ", result.FailedEmails));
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
                var response = new BaseResponse<CreateBulkWaitlistResult>(
                    false,
                    "An error occurred during bulk import. Please contact support.",
                    null);
            return StatusCode(500, response);
        }
    }
}
