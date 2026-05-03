using Application.Commands.Payments;
using Application.Queries.Payments;
using Domain.Enums;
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

    public PaymentController(
        IMediator mediator,
        IConfiguration configuration)
    {
        _mediator = mediator;
        _configuration = configuration;
    }

    [HttpGet("checkout-summary")]
    public async Task<ActionResult<BaseResponse<CheckoutSummaryResult>>> GetCheckoutSummary(
        [FromQuery] TaxReturnsPackageKey? packageKey,
        [FromQuery] PlanType? planType,
        [FromQuery] Guid? subscriptionId)
    {
        var query = new GetCheckoutSummaryQuery
        {
            PackageKey = packageKey,
            PlanType = planType,
            SubscriptionId = subscriptionId
        };

        var result = await _mediator.Send(query);
        return Ok(new BaseResponse<CheckoutSummaryResult>(true, "Checkout summary retrieved successfully", result));
    }

    /// <summary>
    /// Get pricing for all VAT remittance plans (Single, Bundle, Overdue).
    /// </summary>
    [HttpGet("vat-remittance-pricing")]
    public async Task<ActionResult<BaseResponse<VATRemittancePricingResponse>>> GetVATRemittancePricing([FromQuery] GetVATRemittancePricingQuery query, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(new BaseResponse<VATRemittancePricingResponse>(true, "VAT remittance pricing retrieved successfully", result));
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
        var result = await _mediator.Send(command);
        return Ok(new BaseResponse<InitializePaymentResult>(true, "Payment initialized successfully. Redirect user to authorization URL", result));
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
        var result = await _mediator.Send(command);
        return Ok(new BaseResponse<InitializePaymentResult>(true, "Payment initialized successfully. Redirect user to authorization URL", result));
    }

    /// <summary>
    /// Initialize payment for VAT remittance (single month, bundle, or overdue months).
    /// </summary>
    [HttpPost("initialize-vat-remittance")]
    public async Task<ActionResult<BaseResponse<InitializePaymentResult>>> InitializeVATRemittancePayment([FromBody] InitializeVATRemittancePaymentCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(new BaseResponse<InitializePaymentResult>(true, "VAT remittance payment initialized successfully. Redirect user to authorization URL", result));
    }

    /// <summary>
    /// Get payment session details by ID
    /// </summary>
    //[HttpGet("{paymentSessionId}")]
    //public async Task<ActionResult<BaseResponse<GetPaymentSessionResult>>> GetPaymentSession(Guid paymentSessionId)
    //{
    //    var query = new GetPaymentSessionQuery { PaymentSessionId = paymentSessionId };
    //    var result = await _mediator.Send(query);

    //    return Ok(new BaseResponse<GetPaymentSessionResult>(
    //        true,
    //        "Payment session retrieved successfully",
    //        result));
    //}

    /// <summary>
    /// Payment callback endpoint (redirect from payment provider)
    /// </summary>
    /// <remarks>
    /// This endpoint is called by the payment provider after user completes payment.
    /// It only redirects to frontend - verification is handled via webhook.
    /// </remarks>
    [AllowAnonymous]
    [HttpGet("callback")]
    public async Task<IActionResult> PaymentCallback(
        [FromQuery] string reference,
        [FromServices] Application.Interfaces.IPaymentProviderFactory paymentProviderFactory)
    {
        if (string.IsNullOrEmpty(reference))
        {
            return Redirect($"{GetFrontendUrl()}/dashboard/payment?reference=none&status=failed&reason=invalid_reference");
        }

        try
        {
            var provider = paymentProviderFactory.GetProvider(Domain.Enums.ProviderChannel.Paystack);
            var verification = await provider.VerifyPaymentAsync(reference);

            if (verification.Success && verification.Status == "success")
            {
                return Redirect($"{GetFrontendUrl()}/dashboard/payment?reference={reference}&status=success");
            }

            return Redirect($"{GetFrontendUrl()}/dashboard/payment?reference={reference}&status=failed&reason=verification_failed");
        }
        catch
        {
            return Redirect($"{GetFrontendUrl()}/dashboard/payment?reference={reference}&status=failed&reason=verification_error");
        }
    }

    private string GetFrontendUrl()
    {
        return _configuration.GetValue<string>("EmailSettings:BaseFrontendUrl") ?? "https://filemytax.ng";
    }
}
