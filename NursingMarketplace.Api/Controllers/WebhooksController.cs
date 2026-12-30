using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Payment;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Signed payment provider webhook endpoints.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/v1/webhooks/payments")]
public sealed class WebhooksController(IPaymentService paymentService)
    : ControllerBase
{
    /// <summary>
    /// Processes a signed payment provider callback and updates payment state idempotently.
    /// </summary>
    /// <param name="provider">Payment provider name, for example Fake or Paymob.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Webhook accepted or already processed.</response>
    /// <response code="400"><c>INVALID_WEBHOOK_SIGNATURE</c> or <c>INVALID_WEBHOOK_PAYLOAD</c>: the callback is invalid.</response>
    /// <response code="404"><c>PAYMENT_PROVIDER_NOT_FOUND</c>: the provider is unknown.</response>
    [HttpPost("{provider}")]
    [ProblemResponseExample(400, "INVALID_WEBHOOK_SIGNATURE", "The webhook signature is invalid.")]
    [ProblemResponseExample(400, "INVALID_WEBHOOK_PAYLOAD", "The webhook payload is invalid.")]
    [ProblemResponseExample(404, "PAYMENT_PROVIDER_NOT_FOUND", "The payment provider was not found.")]
    [ProducesResponseType(typeof(PaymentWebhookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Receive(
        string provider,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);

        var signature = Request.Headers["X-Webhook-Signature"].FirstOrDefault()
            ?? Request.Headers["X-Signature"].FirstOrDefault()
            ?? Request.Query["hmac"].FirstOrDefault()
            ?? Request.Query["signature"].FirstOrDefault();

        var result = await paymentService.ProcessWebhookAsync(
            provider,
            payload,
            signature,
            cancellationToken);

        return Ok(result);
    }
}
