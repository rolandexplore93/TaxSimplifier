using Application.Commands.Referrals;
using Application.Common.Logging;
using Application.Queries.Referrals;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[ApiController]
[Route("api/admin/[controller]")]
[Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
public class AdminReferralController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILoggerManager _logger;

    public AdminReferralController(IMediator mediator, ILoggerManager logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Generate referral code for a specific user (Admin operation)
    /// </summary>
    [HttpPost("generate-code/{userId}")]
    public async Task<ActionResult<BaseResponse<GenerateReferralCodeResult>>> GenerateCodeForUser(Guid userId)
    {
        try
        {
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
            _logger.LogError("Admin error generating referral code for user {UserId}", ex, userId);
            return StatusCode(500, new BaseResponse<GenerateReferralCodeResult>(false, "An error occurred", null));
        }
    }

    /// <summary>
    /// Get all reward tiers
    /// </summary>
    [HttpGet("reward-tiers")]
    public async Task<ActionResult<BaseResponse<GetRewardTiersResult>>> GetRewardTiers()
    {
        try
        {
            var query = new GetRewardTiersQuery();
            var result = await _mediator.Send(query);
            return Ok(new BaseResponse<GetRewardTiersResult>(true, result.Message, result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Admin error getting reward tiers", ex);
            return StatusCode(500, new BaseResponse<GetRewardTiersResult>(false, "An error occurred", null));
        }
    }

    /// <summary>
    /// Update a reward tier
    /// </summary>
    [HttpPut("reward-tiers/{tierId}")]
    public async Task<ActionResult<BaseResponse<UpdateRewardTierResult>>> UpdateRewardTier(
        Guid tierId,
        [FromBody] UpdateRewardTierCommand command)
    {
        try
        {
            command.TierId = tierId;
            var result = await _mediator.Send(command);

            if (!result.Success)
            {
                return BadRequest(new BaseResponse<UpdateRewardTierResult>(false, result.Message, null, result.Errors));
            }

            return Ok(new BaseResponse<UpdateRewardTierResult>(true, result.Message, result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Admin error updating reward tier {TierId}", ex, tierId);
            return StatusCode(500, new BaseResponse<UpdateRewardTierResult>(false, "An error occurred", null));
        }
    }

    /// <summary>
    /// Manually credit bonus to a user
    /// </summary>
    [HttpPost("credit-bonus")]
    public async Task<ActionResult<BaseResponse<ManualCreditBonusResult>>> ManualCreditBonus([FromBody] ManualCreditBonusCommand command)
    {
        try
        {
            var result = await _mediator.Send(command);

            if (!result.Success)
            {
                return BadRequest(new BaseResponse<ManualCreditBonusResult>(false, result.Message, null, result.Errors));
            }

            return Ok(new BaseResponse<ManualCreditBonusResult>(true, result.Message, result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Admin error crediting bonus to user {UserId}", ex, command.UserId);
            return StatusCode(500, new BaseResponse<ManualCreditBonusResult>(false, "An error occurred", null));
        }
    }

    /// <summary>
    /// Get user's referral statistics (Admin view)
    /// </summary>
    [HttpGet("users/{userId}/referrals")]
    public async Task<ActionResult<BaseResponse<GetUserReferralsResult>>> GetUserReferrals(Guid userId)
    {
        try
        {
            var query = new GetUserReferralsQuery { UserId = userId };
            var result = await _mediator.Send(query);
            return Ok(new BaseResponse<GetUserReferralsResult>(true, result.Message, result));
        }
        catch (Exception ex)
        {
            _logger.LogError("Admin error getting referrals for user {UserId}", ex, userId);
            return StatusCode(500, new BaseResponse<GetUserReferralsResult>(false, "An error occurred", null));
        }
    }

    /// <summary>
    /// Get user's account balance (Admin view)
    /// </summary>
    [HttpGet("users/{userId}/balance")]
    public async Task<ActionResult<BaseResponse<GetReferralAccountBalanceResult>>> GetUserBalance(Guid userId)
    {
        try
        {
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
            _logger.LogError("Admin error getting balance for user {UserId}", ex, userId);
            return StatusCode(500, new BaseResponse<GetReferralAccountBalanceResult>(false, "An error occurred", null));
        }
    }
}
