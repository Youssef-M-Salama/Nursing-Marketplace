using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Payment;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Admin-only payment refund endpoints.
/// </summary>
[ApiController]
[Authorize(Policy = AppPolicies.RequireAdmin)]
[Route("api/v1/admin/payments")]
public sealed class AdminPaymentsController(
    IRefundService refundService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Refunds part or all of a paid payment.
    /// </summary>
    /// <param name="id">Payment identifier.</param>
    /// <param name="request">Refund amount and reason.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Refund completed.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the refund amount or reason is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>PAYMENT_NOT_FOUND</c>: the payment was not found.</response>
    /// <response code="409"><c>PAYMENT_NOT_REFUNDABLE</c>, <c>REFUND_EXCEEDS_PAID_AMOUNT</c>, <c>REFUND_FAILED</c>, or <c>PAYMENT_PROVIDER_NOT_CONFIGURED</c>: the refund cannot be completed.</response>
    /// <response code="503"><c>PAYMENT_PROVIDER_ERROR</c>: the payment provider request failed.</response>
    [HttpPost("{id:guid}/refund")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "amount", "reason" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "PAYMENT_NOT_FOUND", "The payment was not found.")]
    [ProblemResponseExample(409, "PAYMENT_NOT_REFUNDABLE", "Only paid payments can be refunded.")]
    [ProblemResponseExample(409, "REFUND_EXCEEDS_PAID_AMOUNT", "The refund amount exceeds the remaining paid amount.")]
    [ProblemResponseExample(409, "REFUND_FAILED", "The payment provider could not complete the refund.")]
    [ProblemResponseExample(409, "PAYMENT_PROVIDER_NOT_CONFIGURED", "The payment provider is not available.")]
    [ProblemResponseExample(503, "PAYMENT_PROVIDER_ERROR", "The payment provider request failed.")]
    [ProducesResponseType(typeof(RefundResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Refund(
        Guid id,
        RefundPaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await refundService.RefundAsync(
            id,
            request,
            actorId,
            ipAddress,
            cancellationToken);

        return Ok(result);
    }
}
