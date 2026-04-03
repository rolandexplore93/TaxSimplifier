//using Application.Commands.Waitlists;
//using Application.Common.Logging;
//using Application.Queries.Waitlists;
//using MediatR;
//using Microsoft.AspNetCore.Mvc;
//using Presentation.DTO.Common;

//namespace Presentation.Controllers;

//[ApiController]
//[Route("api/[controller]")]
//public class WaitlistController : ControllerBase
//{
//    private readonly ILogger<WaitlistController> _logger;
//    private readonly IMediator _mediator;
//    private readonly ILoggerManager _loggerManager;

//    public WaitlistController(
//        ILogger<WaitlistController> logger,
//        IMediator mediator,
//        ILoggerManager loggerManager)
//    {
//        _logger = logger;
//        _mediator = mediator;
//        _loggerManager = loggerManager;
//    }

//    /// <summary>
//    /// Join the waitlist
//    /// </summary>
//    /// <param name="command">Email to add to waitlist</param>
//    /// <returns>Success confirmation</returns>
//    [HttpPost("join")]
//    public async Task<ActionResult<BaseResponse<object>>> CreateWaitlist([FromBody] CreateWaitlistCommand command)
//    {
//        var isSuccess = await _mediator.Send(command);

//        var response = new BaseResponse<object>(
//            isSuccess,
//            isSuccess ? "Thank you for joining our waitlist. We will be in touch!" : "Unable to add email to waitlist. Please contact support.",
//            null);

//        return Ok(response);
//    }

//    /// <summary>
//    /// Get all waitlist entries with optional filtering and pagination
//    /// </summary>
//    /// <param name="query">Filter and pagination parameters</param>
//    /// <returns>Paginated list of waitlist entries</returns>
//    [HttpGet]
//    public async Task<ActionResult<BaseResponse<GetWaitlistsResult>>> GetWaitlists([FromQuery] GetWaitlistsQuery query)
//    {
//        _loggerManager.LogInfo(
//            "Retrieving waitlists. Page: {PageNumber}, Size: {PageSize}, EmailFilter: {EmailFilter}",
//            query.PageNumber,
//            query.PageSize,
//            query.EmailFilter ?? "None");

//        try
//        {
//            var result = await _mediator.Send(query);

//            _loggerManager.LogInfo(
//                "Retrieved {Count} waitlists out of {TotalCount} total",
//                result.Waitlists.Count(),
//                result.TotalCount);

//            var baseResponse = new BaseResponse<GetWaitlistsResult>(
//                true,
//                $"Retrieved {result.Waitlists.Count()} waitlist entries.",
//                result);

//            return Ok(baseResponse);
//        }
//        catch (Exception ex)
//        {
//            _loggerManager.LogError("Failed to retrieve waitlists", ex);
//            var response = new BaseResponse<GetWaitlistsResult>(
//                false,
//                "An error occurred while retrieving waitlists. Please contact support.",
//                null);
//            return StatusCode(500, response);
//        }
//    }

//    /// <summary>
//    /// Get a single waitlist entry by ID
//    /// </summary>
//    /// <param name="id">Waitlist entry ID</param>
//    /// <returns>Waitlist entry details</returns>
//    [HttpGet("{id}")]
//    public async Task<ActionResult<BaseResponse<GetWaitlistResult>>> GetWaitlist(int id)
//    {
//        _loggerManager.LogInfo("Retrieving waitlist entry with ID: {Id}", id);

//        try
//        {
//            var query = new GetWaitlistByIdQuery { Id = id };
//            var waitlist = await _mediator.Send(query);

//            if (waitlist == null)
//            {
//                _loggerManager.LogWarning("Waitlist entry with ID {Id} not found", id);
//                var notFoundResponse = new BaseResponse<GetWaitlistResult>(
//                    false,
//                    $"Waitlist entry with ID {id} not found.",
//                    null);
//                return NotFound(notFoundResponse);
//            }

//            _loggerManager.LogInfo("Successfully retrieved waitlist entry with ID: {Id}", id);

//            var response = new BaseResponse<GetWaitlistResult>(
//                    true,
//                    "Waitlist entry retrieved successfully.",
//                    waitlist);

//            return Ok(response);
//        }
//        catch (Exception ex)
//        {
//            _loggerManager.LogError("Failed to retrieve waitlist entry with ID {Id}", ex, id);
//            var response = new BaseResponse<GetWaitlistResult>(
//                    false,
//                    "An error occurred while retrieving the waitlist entry. Please contact support.",
//                    null);
//            return StatusCode(500, response);
//        }
//    }

//    /// <summary>
//    /// Bulk add waitlist entries (Internal use only - for migrating from Supabase)
//    /// </summary>
//    /// <param name="command">Bulk waitlist command containing multiple entries</param>
//    /// <returns>Result summary with success/failure counts</returns>
//    [HttpPost("add-bulk")]
//    public async Task<ActionResult<BaseResponse<CreateBulkWaitlistResult>>> CreateBulkWaitlist([FromBody] CreateBulkWaitlistCommand command)
//    {
//        _loggerManager.LogInfo("Starting bulk waitlist import. Total entries: {TotalEntries}", command.Entries.Count);

//        try
//        {
//            var result = await _mediator.Send(command);

//            _loggerManager.LogInfo(
//                "Bulk waitlist import completed. Total: {Total}, Success: {Success}, Failed: {Failed}",
//                result.TotalCount,
//                result.SuccessCount,
//                result.FailedCount);

//            if (result.FailedCount > 0)
//            {
//                _loggerManager.LogWarning(
//                "Bulk import had {FailedCount} failures. Failed emails: {FailedEmails}",
//                result.FailedCount,
//                string.Join(", ", result.FailedEmails));
//            }

//            var success = result.SuccessCount > 0;
//            var message = result.FailedCount == 0
//                ? $"Successfully added all {result.SuccessCount} waitlist entries."
//                : $"Added {result.SuccessCount} of {result.TotalCount} entries. {result.FailedCount} failed.";

//            var response = new BaseResponse<CreateBulkWaitlistResult>(success, message, result);
//            return Ok(response);
//        }
//        catch (Exception ex)
//        {
//            _loggerManager.LogError("Bulk waitlist import failed", ex);
//            var response = new BaseResponse<CreateBulkWaitlistResult>(
//            false,
//            "An error occurred during bulk import. Please contact support.",
//            null);
//            return StatusCode(500, response);
//        }
//    }

//}
