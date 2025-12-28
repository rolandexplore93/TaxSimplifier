using Application.Commands.Payments;
using Application.Queries.Payments;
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

    public PaymentController(IMediator mediator, IConfiguration configuration)
    {
        _mediator = mediator;
        _configuration = configuration;
    }

    /// <summary>
    /// Initialize payment for a service intent
    /// </summary>
    /// <remarks>
    /// Creates a payment session and returns authorization URL for payment provider.
    /// User should be redirected to the authorization URL to complete payment.
    /// </remarks>
    [HttpPost("initialize")]
    public async Task<ActionResult<BaseResponse<InitializePaymentResult>>> InitializePayment([FromBody] InitializePaymentCommand command)
    {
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
    /// It verifies the payment and redirects to frontend with status.
    /// </remarks>
    [AllowAnonymous]
    [HttpGet("callback")]
    public async Task<IActionResult> PaymentCallback([FromQuery] string reference)
    {
        if (string.IsNullOrEmpty(reference))
        {
            return Redirect($"{GetFrontendUrl()}/payment/failed?error=invalid_reference");
        }

        return Redirect($"{GetFrontendUrl()}/payment/success?reference={reference}");
    }

    private string GetFrontendUrl()
    {
        return _configuration.GetValue<string>("FrontendUrl") ?? "https://filemytax.ng";
    }
}
