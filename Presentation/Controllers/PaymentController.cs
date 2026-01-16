using Application.Commands.Payments;
using Application.Queries.Payments;
using Application.Services.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class PaymentController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IConfiguration _configuration;
    private readonly IUserIpAccessor _userIpAccessor;

    public PaymentController(
        IMediator mediator,
        IConfiguration configuration,
        IUserIpAccessor userIpAccessor)
    {
        _mediator = mediator;
        _configuration = configuration;
        _userIpAccessor = userIpAccessor;
    }

    /// <summary>
    /// Initialize payment for a service intent (from registration flow)
    /// </summary>
    /// <remarks>
    /// Creates a payment session and returns authorization URL for payment provider.
    /// User should be redirected to the authorization URL to complete payment.
    /// </remarks>
    [HttpPost("initialize")]
    public async Task<ActionResult<BaseResponse<InitializePaymentResult>>> InitializePayment([FromBody] InitializePaymentCommand command)
    {
        command.IpAddress = _userIpAccessor.GetUserIp() ?? "unknown";
        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<InitializePaymentResult>(
            true,
            "Payment initialized successfully. Redirect user to authorization URL",
            result));
    }

    /// <summary>
    /// Initialize payment for a tax plan (logged-in user from dashboard)
    /// </summary>
    /// <remarks>
    /// For users who registered without a service intent and want to activate a tax plan.
    /// Creates a payment session and returns authorization URL for payment provider.
    /// </remarks>
    [HttpPost("initialize-tax-plan")]
    public async Task<ActionResult<BaseResponse<InitializePaymentResult>>> InitializeTaxPlanPayment([FromBody] InitializeTaxPlanPaymentCommand command)
    {
        command.IpAddress = _userIpAccessor.GetUserIp() ?? "unknown";
        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<InitializePaymentResult>(
            true,
            "Payment initialized successfully. Redirect user to authorization URL",
            result));
    }

    /// <summary>
    /// Get payment session details by ID
    /// </summary>
    [HttpGet("{paymentSessionId}")]
    public async Task<ActionResult<BaseResponse<GetPaymentSessionResult>>> GetPaymentSession(Guid paymentSessionId)
    {
        var query = new GetPaymentSessionQuery { PaymentSessionId = paymentSessionId };
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetPaymentSessionResult>(
            true,
            "Payment session retrieved successfully",
            result));
    }

    /// <summary>
    /// Payment callback endpoint (redirect from payment provider)
    /// </summary>
    /// <remarks>
    /// This endpoint is called by the payment provider after user completes payment.
    /// It only redirects to frontend - verification is handled via webhook.
    /// </remarks>
    [AllowAnonymous]
    [HttpGet("dashboard/callback")]
    public async Task<IActionResult> PaymentCallback([FromQuery] string reference)
    {
        if (string.IsNullOrEmpty(reference))
        {
            return Redirect($"{GetFrontendUrl()}/dashboard/payment/failed?error=invalid_reference");
        }

        return Redirect($"{GetFrontendUrl()}/dashboard/payment/success?reference={reference}");
    }

    private string GetFrontendUrl()
    {
        return _configuration.GetValue<string>("EmailSettings:BaseFrontendUrl") ?? "https://filemytax.ng";
    }
}
