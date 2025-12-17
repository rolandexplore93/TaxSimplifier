using Application.Commands.Referrals;
using Application.Common.Logging;
using Application.Queries.Referrals;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;
using System.Security.Claims;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class ReferralController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILoggerManager _logger;

    public ReferralController(IMediator mediator, ILoggerManager logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Get current user's referral code
    /// </summary>
    [HttpGet("my-code")]
    public async Task<ActionResult<BaseResponse<GetUserReferralCodeResult>>> GetMyReferralCode()
    {
        try
        {
            var userId = GetCurrentUserId();
            var query = new GetUserReferralCodeQuery { UserId = userId };
            var result = await _mediator.Send(query);

            if (!result.Success)
            {
                return NotFound(new BaseResponse<GetUserReferralCodeResult>(false, result.Message, null));
            }
            return Ok(new BaseResponse<GetUserReferralCodeResult>(true, result.Message, result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error getting referral code", ex);
            return StatusCode(500, new BaseResponse<GetUserReferralCodeResult>(false, "An error occurred", null));
        }
    }

    /// <summary>
    /// Generate referral code for current user
    /// </summary>
    [HttpPost("generate-code")]
    public async Task<ActionResult<BaseResponse<GenerateReferralCodeResult>>> GenerateReferralCode()
    {
        try
        {
            var userId = GetCurrentUserId();
            var command = new GenerateReferralCodeCommand { UserId = userId };
            var result = await _mediator.Send(command);

            if (!result.Success)
            {
                return BadRequest(new BaseResponse<GenerateReferralCodeResult>(false, result.Message, null, result.Errors));
            }
            return Ok(new BaseResponse<GenerateReferralCodeResult>(true, result.Message, result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error generating referral code", ex);
            return StatusCode(500, new BaseResponse<GenerateReferralCodeResult>(false, "An error occurred", null));
        }
    }

    /// <summary>
    /// Get current user's referral account balance
    /// </summary>
    [HttpGet("account/balance")]
    public async Task<ActionResult<BaseResponse<GetReferralAccountBalanceResult>>> GetAccountBalance()
    {
        try
        {
            var userId = GetCurrentUserId();
            var query = new GetReferralAccountBalanceQuery { UserId = userId };
            var result = await _mediator.Send(query);

            if (!result.Success)
            {
                return NotFound(new BaseResponse<GetReferralAccountBalanceResult>(false, result.Message, null));
            }
            return Ok(new BaseResponse<GetReferralAccountBalanceResult>(true, result.Message, result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error getting account balance", ex);
            return StatusCode(500, new BaseResponse<GetReferralAccountBalanceResult>(false, "An error occurred", null));
        }
    }

    /// <summary>
    /// Get all referrals made by current user
    /// </summary>
    [HttpGet("my-referrals")]
    public async Task<ActionResult<BaseResponse<GetUserReferralsResult>>> GetMyReferrals()
    {
        try
        {
            var userId = GetCurrentUserId();
            var query = new GetUserReferralsQuery { UserId = userId };
            var result = await _mediator.Send(query);
            return Ok(new BaseResponse<GetUserReferralsResult>(true, result.Message, result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error getting referrals", ex);
            return StatusCode(500, new BaseResponse<GetUserReferralsResult>(false, "An error occurred", null));
        }
    }

    /// <summary>
    /// Get transaction history for current user
    /// </summary>
    [HttpGet("transactions")]
    public async Task<ActionResult<BaseResponse<GetReferralTransactionsResult>>> GetTransactions(
        [FromQuery] int page = 1,
   [FromQuery] int pageSize = 20)
    {
        try
        {
            var userId = GetCurrentUserId();
            var query = new GetReferralTransactionsQuery
            {
                UserId = userId,
                Page = page,
                PageSize = pageSize
            };

            var result = await _mediator.Send(query);
            return Ok(new BaseResponse<GetReferralTransactionsResult>(true, result.Message, result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error getting transactions", ex);
            return StatusCode(500, new BaseResponse<GetReferralTransactionsResult>(false, "An error occurred", null));
        }
    }

    /// <summary>
    /// Validate a referral code (public endpoint for registration)
    /// </summary>
    [HttpPost("validate")]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public async Task<ActionResult<BaseResponse<ValidateReferralCodeResult>>> ValidateReferralCode([FromBody] ValidateReferralCodeCommand command)
    {
        try
        {
            var result = await _mediator.Send(command);
            return Ok(new BaseResponse<ValidateReferralCodeResult>(result.IsValid, result.Message, result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error validating referral code", ex);
            return StatusCode(500, new BaseResponse<ValidateReferralCodeResult>(false, "An error occurred", null));
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim))
        {
            throw new UnauthorizedAccessException("User not authenticated");
        }

        return Guid.Parse(userIdClaim);
    }
}
