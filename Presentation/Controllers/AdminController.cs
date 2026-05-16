using Application.Commands.Admin;
using Application.Commands.FeatureEntitlements;
using Application.Commands.Payments;
using Application.Commands.Referrals;
using Application.Common.Logging;
using Application.Queries.Referrals;
using Authorization.Behaviors;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILoggerManager _logger;
    private readonly ICurrentUserService _currentUserService;

    public AdminController(
        IMediator mediator, 
        ILoggerManager logger, 
        ICurrentUserService currentUserService)
    {
        _mediator = mediator;
        _logger = logger;
        _currentUserService = currentUserService;
    }

    /// <summary>
    /// Generate referral code for a specific user
    /// </summary>
    [HttpPost("generate-code/{userId}")]
    public async Task<ActionResult<BaseResponse<GenerateReferralCodeResult>>> GenerateCodeForUser(Guid userId)
    {
        try
        {
            var command = new GenerateReferralCodeCommand { UserId = userId };
            var result = await _mediator.Send(command);
            return Ok(new BaseResponse<GenerateReferralCodeResult>(true, "Referral code generated successfully", result));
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
            return Ok(new BaseResponse<GetRewardTiersResult>(true, "Reward tiers retrieved successfully", result));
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
    [HttpPatch("reward-tiers/{tierId}")]
    public async Task<ActionResult<BaseResponse<object>>> UpdateRewardTier(
        Guid tierId,
        [FromBody] UpdateRewardTierCommand command)
    {
        try
        {
            command.TierId = tierId;
            await _mediator.Send(command);
            return Ok(new BaseResponse<object>(true, "Reward tier updated successfully", null));
        }
        catch (Exception ex)
        {
            _logger.LogError("Admin error updating reward tier {TierId}", ex, tierId);
            return StatusCode(500, new BaseResponse<object>(false, "An error occurred", null));
        }
    }

    /// <summary>
    /// Manually trigger payment fulfillment for a successful payment that failed during subscription/billing creation
    /// </summary>
    [HttpPost("manual-fulfillment")]
    public async Task<ActionResult<BaseResponse<object>>> ManualFulfillPayment(
        [FromBody] ManualFulfillPaymentCommand command)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        command.AdminUserId = userContext?.UserId ?? Guid.Empty;

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            $"Payment fulfillment completed for the tax profile associated with {result.PaymentReference}.",
            result));
    }

    /// <summary>
    /// Manually credit bonus to a user
    /// </summary>
    //[HttpPost("credit-bonus")]
    //public async Task<ActionResult<BaseResponse<ManualCreditBonusResult>>> ManualCreditBonus([FromBody] ManualCreditBonusCommand command)
    //{
    //    try
    //    {
    //        var result = await _mediator.Send(command);
    //        return Ok(new BaseResponse<ManualCreditBonusResult>(true, "Bonus credited successfully", result));
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError("Admin error crediting bonus to user {UserId}", ex, command.UserId);
    //        return StatusCode(500, new BaseResponse<ManualCreditBonusResult>(false, "An error occurred", null));
    //    }
    //}

    /// <summary>
    /// Get user's referral statistics
    /// </summary>
    //[HttpGet("users/{userId}/referrals")]
    //public async Task<ActionResult<BaseResponse<GetUserReferralsResult>>> GetUserReferrals(Guid userId)
    //{
    //    try
    //    {
    //        var query = new GetUserReferralsQuery { UserId = userId };
    //        var result = await _mediator.Send(query);
    //        return Ok(new BaseResponse<GetUserReferralsResult>(true, "Referrals retrieved successfully", result));
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError("Admin error getting referrals for user {UserId}", ex, userId);
    //        return StatusCode(500, new BaseResponse<GetUserReferralsResult>(false, "An error occurred", null));
    //    }
    //}

    /// <summary>
    /// Get user's account balance
    /// </summary>
    //[HttpGet("users/{userId}/balance")]
    //public async Task<ActionResult<BaseResponse<GetReferralAccountBalanceResult>>> GetUserBalance(Guid userId)
    //{
    //    try
    //    {
    //        var query = new GetReferralAccountBalanceQuery { UserId = userId };
    //        var result = await _mediator.Send(query);
    //        return Ok(new BaseResponse<GetReferralAccountBalanceResult>(true, "Account balance retrieved successfully", result));
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError("Admin error getting balance for user {UserId}", ex, userId);
    //        return StatusCode(500, new BaseResponse<GetReferralAccountBalanceResult>(false, "An error occurred", null));
    //    }
    //}

    /// <summary>
    /// Bulk update feature entitlement usage limit for all entitlements matching a feature key and plan type
    /// </summary>
    [HttpPatch("feature-entitlements/bulk-update-limit")]
    public async Task<ActionResult<BaseResponse<UpdateFeatureEntitlementLimitBulkResult>>> BulkUpdateFeatureEntitlementLimit([FromBody] UpdateFeatureEntitlementLimitBulkCommand command)
    {
        var result = await _mediator.Send(command);
        return Ok(new BaseResponse<UpdateFeatureEntitlementLimitBulkResult>(true, $"Updated {result.UpdatedCount} entitlements", result));
    }

    /// <summary>
    /// Update feature entitlement usage limit for a specific tax profile
    /// </summary>
    [HttpPatch("feature-entitlements/{taxFilingCaseId}")]
    public async Task<ActionResult<BaseResponse<object>>> UpdateTaxProfileFeatureEntitlement(Guid taxFilingCaseId, [FromBody] UpdateTaxProfileFeatureEntitlementCommand command)
    {
        command.TaxFilingCaseId = taxFilingCaseId;
        await _mediator.Send(command);
        return Ok(new BaseResponse<object>(true, "Feature entitlement updated successfully", null));
    }

    /// <summary>
    ///  Backfills TaxFilingCaseId on existing entitlement
    /// </summary>
    [HttpPost("feature-entitlements/backfill-tax-filing-case")]
    public async Task<ActionResult<BaseResponse<BackfillEntitlementTaxFilingCaseResult>>> BackfillEntitlementTaxFilingCase()
    {
        var result = await _mediator.Send(new BackfillEntitlementTaxFilingCaseCommand());
        return Ok(new BaseResponse<BackfillEntitlementTaxFilingCaseResult>(true, $"Backfill completed: {result.UpdatedCount} updated, {result.SkippedCount} skipped", result));
    }

    /// <summary>
    /// Creates missing entitlements, updates limits/enabled state, preserves UsedCount. Idempotency.
    /// </summary>
    [HttpPost("feature-entitlements/backfill-sync")]
    public async Task<ActionResult<BaseResponse<SyncFeatureEntitlementsResult>>> SyncFeatureEntitlements()
    {
        var result = await _mediator.Send(new SyncFeatureEntitlementsCommand());
        return Ok(new BaseResponse<SyncFeatureEntitlementsResult>(true, $"Sync completed: {result.SubscriptionsProcessed} processed, {result.EntitlementsCreated} created, {result.EntitlementsUpdated} updated, {result.SubscriptionsSkipped} skipped", result));
    }

    /// <summary>
    /// Backfills VATRemittance rows (Jan–Dec) for every tax filing case in the system.
    /// Idempotent — skips months that already have a record.
    /// </summary>
    [HttpPost("vat-remittance/backfill")]
    public async Task<ActionResult<BaseResponse<BackfillVATRemittanceResult>>> BackfillVATRemittance(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new BackfillVATRemittanceCommand(), cancellationToken);
        return Ok(new BaseResponse<BackfillVATRemittanceResult>(true, $"Backfill completed: {result.TaxProfilesProcessed} profiles processed, {result.RowsCreated} rows created, {result.RowsSkipped} rows skipped, {result.TaxProfilesSkipped} profiles failed", result));
    }

    /// <summary>
    /// Hard-delete one or more users and every record linked to them across all tables.
    /// Use this for cleaning up test accounts only.
    /// </summary>
    [HttpDelete("purge-test-users")]
    public async Task<ActionResult<BaseResponse<PurgeTestUsersResult>>> PurgeTestUsers([FromBody] PurgeTestUsersCommand command)
    {
        var result = await _mediator.Send(command);
        var message = $"{result.Purged.Count} user(s) purged, {result.NotFound.Count} not found.";
        return Ok(new BaseResponse<PurgeTestUsersResult>(true, message, result));
    }
}
