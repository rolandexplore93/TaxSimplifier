using Application.Commands.Payments;
using Application.Common.Logging;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[ApiController]
[Route("api/webhooks/payment")]
public class PaymentWebhookController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILoggerManager _logger;

    public PaymentWebhookController(IMediator mediator, ILoggerManager logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Paystack payment webhook endpoint
    /// </summary>
    [HttpPost("paystack")]
    public async Task<IActionResult> PaystackWebhook()
    {
        
        _logger.LogInfo("Received Paystack webhook");

        try
        {
            var payload = await ReadRequestBodyAsync();
            var signature = Request.Headers["x-paystack-signature"].ToString();

            if (string.IsNullOrEmpty(signature))
            {
                _logger.LogWarning("Missing Paystack webhook signature");
                return BadRequest(new BaseResponse<object>(false, "Invalid signature", null));
            }

            var command = new ProcessPaymentWebhookCommand
            {
                ProviderChannel = ProviderChannel.Paystack,
                Payload = payload,
                Signature = signature
            };

            var result = await _mediator.Send(command);

            return result
                ? Ok(new BaseResponse<object>(true, "Webhook processed successfully", null))
                : BadRequest(new BaseResponse<object>(false, "Webhook processing failed", null));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error processing Paystack webhook", ex);
            return BadRequest(new BaseResponse<object>(false, "Webhook processing failed", null));
        }
    }

    /*
    /// <summary>
    /// Flutterwave payment webhook endpoint
    /// </summary>
    [HttpPost("flutterwave")]
    public async Task<IActionResult> FlutterwaveWebhook()
    {
        _logger.LogInfo("Received Flutterwave webhook");

        try
        {
            var payload = await ReadRequestBodyAsync();
            var signature = Request.Headers["verif-hash"].ToString();

            if (string.IsNullOrEmpty(signature))
            {
                _logger.LogWarning("Missing Flutterwave webhook signature");
                return BadRequest(new BaseResponse<object>(false, "Invalid signature", null));
            }

            var command = new ProcessPaymentWebhookCommand
            {
                ProviderChannel = ProviderChannel.Paystack,
                Payload = payload,
                Signature = signature
            };

            var result = await _mediator.Send(command);

            return result
                ? Ok(new BaseResponse<object>(true, "Webhook processed successfully", null))
                : BadRequest(new BaseResponse<object>(false, "Webhook processing failed", null));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error processing Flutterwave webhook", ex);
            return BadRequest(new BaseResponse<object>(false, "Webhook processing failed", null));
        }
    }

    /// <summary>
    /// Stripe payment webhook endpoint (placeholder)
    /// </summary>
    [HttpPost("stripe")]
    public async Task<IActionResult> StripeWebhook()
    {
        _logger.LogInfo("Received Stripe webhook");

        try
        {
            var payload = await ReadRequestBodyAsync();
            _logger.LogInfo("Stripe webhook payload: {Payload}", payload);

            return Ok(new BaseResponse<object>(true, "Webhook received (not implemented)", null));
        }
        catch (Exception ex)
        {
            _logger.LogError("Error processing Stripe webhook", ex);
            return BadRequest(new BaseResponse<object>(false, "Webhook processing failed", null));
        }
    }
    */

    private async Task<string> ReadRequestBodyAsync()
    {
        using var reader = new StreamReader(Request.Body);
        return await reader.ReadToEndAsync();
    }
}
