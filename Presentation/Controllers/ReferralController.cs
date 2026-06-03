using Application.Commands.Referrals;
using Application.Common.Logging;
using Application.DTOs.Referral;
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

    public ReferralController(
        IMediator mediator, 
        ILoggerManager logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Get referral dashboard with all user referral information
    /// </summary>
    /// <remarks>
    /// Returns aggregated referral data including:
    /// - Referral code and link
    /// - Balance information (available, pending, total earnings, withdrawn)
    /// - Referral statistics (total referrals, active referrals)
    /// - Daily withdrawal status
    /// - User's saved bank accounts
    /// </remarks>
    [HttpGet("dashboard")]
    public async Task<ActionResult<BaseResponse<ReferralDashboardDto>>> GetDashboard()
    {
        var userId = GetCurrentUserId();
        var query = new GetReferralDashboardQuery { UserId = userId };
        var result = await _mediator.Send(query);
        return Ok(new BaseResponse<ReferralDashboardDto>(true, "Referral dashboard retrieved successfully", result));
    }

    /// <summary>
    /// Request withdrawal from referral earnings
    /// </summary>
    /// <remarks>
    /// Rules:
    /// - Minimum withdrawal: 1000 NGN
    /// - Maximum 1 withdrawal per day
    /// - Bank account details are saved automatically
    /// </remarks>
    [HttpPost("withdraw")]
    public async Task<ActionResult<BaseResponse<object>>> RequestWithdrawal([FromBody] RequestWithdrawalCommand command)
    {
        var userId = GetCurrentUserId();
        command.UserId = userId;
        var result = await _mediator.Send(command);
        return Ok(new BaseResponse<object>(result.Success, result.Message, null));
    }

    /// <summary>
    /// Get the current user's withdrawal history
    /// </summary>
    /// <remarks>
    [HttpGet("withdrawals")]
    public async Task<ActionResult<BaseResponse<IReadOnlyList<WithdrawalHistoryItemDto>>>> GetWithdrawals()
    {
        var userId = GetCurrentUserId();
        var query = new GetWithdrawalHistoryQuery { UserId = userId };
        var result = await _mediator.Send(query);
        return Ok(new BaseResponse<IReadOnlyList<WithdrawalHistoryItemDto>>(true, "Withdrawal history retrieved successfully", result));
    }

    /*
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

            if (string.IsNullOrEmpty(result.Code))
            {
                return NotFound(new BaseResponse<GetUserReferralCodeResult>(false, "No referral code found for this user", null));
            }

            return Ok(new BaseResponse<GetUserReferralCodeResult>(true, "Referral code retrieved successfully", result));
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

            return Ok(new BaseResponse<GenerateReferralCodeResult>(true, "Referral code generated successfully", result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error generating referral code", ex);
            return StatusCode(500, new BaseResponse<GenerateReferralCodeResult>(false, "An error occurred", null));
        }
    }
    */

    /// <summary>
    /// Get current user's referral account balance
    /// </summary>
    //[HttpGet("account/balance")]
    //public async Task<ActionResult<BaseResponse<GetReferralAccountBalanceResult>>> GetAccountBalance()
    //{
    //    try
    //    {
    //        var userId = GetCurrentUserId();
    //        var query = new GetReferralAccountBalanceQuery { UserId = userId };
    //        var result = await _mediator.Send(query);
    //        return Ok(new BaseResponse<GetReferralAccountBalanceResult>(true, "Account balance retrieved successfully", result));
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError("Error getting account balance", ex);
    //        return StatusCode(500, new BaseResponse<GetReferralAccountBalanceResult>(false, "An error occurred", null));
    //    }
    //}

    /// <summary>
    /// Get all referrals made by current user
    /// </summary>
    //[HttpGet("my-referrals")]
    //public async Task<ActionResult<BaseResponse<GetUserReferralsResult>>> GetMyReferrals()
    //{
    //    try
    //    {
    //        var userId = GetCurrentUserId();
    //        var query = new GetUserReferralsQuery { UserId = userId };
    //        var result = await _mediator.Send(query);
    //        return Ok(new BaseResponse<GetUserReferralsResult>(true, "Referrals retrieved successfully", result));
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError("Error getting referrals", ex);
    //        return StatusCode(500, new BaseResponse<GetUserReferralsResult>(false, "An error occurred", null));
    //    }
    //}

    /// <summary>
    /// Get transaction history for current user
    /// </summary>
    //[HttpGet("transactions")]
    //public async Task<ActionResult<BaseResponse<GetReferralTransactionsResult>>> GetTransactions(
    //    [FromQuery] int page = 1,
    //    [FromQuery] int pageSize = 20)
    //{
    //    try
    //    {
    //        var userId = GetCurrentUserId();
    //        var query = new GetReferralTransactionsQuery
    //        {
    //            UserId = userId,
    //            Page = page,
    //            PageSize = pageSize
    //        };

    //        var result = await _mediator.Send(query);
    //        return Ok(new BaseResponse<GetReferralTransactionsResult>(true, "Transactions retrieved successfully", result));
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError("Error getting transactions", ex);
    //        return StatusCode(500, new BaseResponse<GetReferralTransactionsResult>(false, "An error occurred", null));
    //    }
    //}

    /*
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
            string message = result.IsValid ? "Referral code is valid" : "Invalid or expired referral code";
            return Ok(new BaseResponse<ValidateReferralCodeResult>(result.IsValid, message, result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error validating referral code", ex);
            return StatusCode(500, new BaseResponse<ValidateReferralCodeResult>(false, "An error occurred", null));
        }
    }
    */

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim))
        {
            throw new UnauthorizedAccessException("Please login to perform this action");
        }

        return Guid.Parse(userIdClaim);
    }
}
