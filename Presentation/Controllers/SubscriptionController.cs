using Application.Commands.Subscriptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class SubscriptionController : ControllerBase
{
    private readonly IMediator _mediator;

    public SubscriptionController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Activate free trial for a tax plan (logged-in user)
    /// </summary>
    /// <remarks>
    /// For users who want to start a free trial from the dashboard.
    /// Eligibility rules:
    /// - One free trial per user per tax category, ever
    /// - PIT Individual: 1 free trial lifetime
    /// - PIT Business: 1 free trial lifetime
    /// - CIT Company: 1 free trial lifetime
    /// TIN is no longer required at activation — collected later when user views the tax profile.
    /// </remarks>
    [HttpPost("activate-free-trial")]
    public async Task<ActionResult<BaseResponse<ActivateTaxPlanFreeTrialResult>>> ActivateFreeTrial(
        [FromBody] ActivateTaxPlanFreeTrialCommand command)
    {
        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<ActivateTaxPlanFreeTrialResult>(
            true,
            "Free trial activated successfully",
            result));
    }

    /// <summary>
    /// Activate tax profile for a TPC client by TPN.
    /// </summary>
    [HttpPost("tpc/clients/{clientUserId}/activate")]
    public async Task<ActionResult<BaseResponse<object>>> ActivateForTpcClient(
        Guid clientUserId,
        [FromBody] ActivateTaxPlanCommand command)
    {
        command.ClientUserId = clientUserId;
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(true, "Tax profile activated successfully", null));
    }
}
