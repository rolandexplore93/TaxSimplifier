using Application.Commands.Payments;
using Application.Common.Logging;
using Application.Services.Identity;
using Authorization.Behaviors;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[ApiController]
[Route("api/admin/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminPaymentController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserIpAccessor _userIpAccessor;
    private readonly ILoggerManager _logger;

    public AdminPaymentController(
        IMediator mediator,
        ICurrentUserService currentUserService,
        IUserIpAccessor userIpAccessor,
        ILoggerManager logger)
    {
        _mediator = mediator;
        _currentUserService = currentUserService;
        _userIpAccessor = userIpAccessor;
        _logger = logger;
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
        command.IpAddress = _userIpAccessor.GetUserIp();

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            $"Payment fulfillment completed for the tax profile associated with {result.PaymentReference}.",
            result));
    }
}
