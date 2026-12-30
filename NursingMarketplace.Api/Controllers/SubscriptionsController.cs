using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Payment;
using NursingMarketplace.Business.Dtos.Subscription;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Approved-nurse subscription plans, current subscription, and offer quota.
/// </summary>
[ApiController]
[Authorize(Policy = AppPolicies.ApprovedNurse)]
[Route("api/v1")]
public sealed class SubscriptionsController(
    ISubscriptionService subscriptionService,
    IPaymentService paymentService,
    IQuotaService quotaService,
    ICurrentNurseAccessor nurseAccessor,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Lists subscription plans available to approved nurses.
    /// </summary>
    /// <response code="200">Active subscription plans returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an approved nurse.</response>
    [HttpGet("subscription-plans")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(IReadOnlyList<SubscriptionPlanResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPlans(CancellationToken cancellationToken)
    {
        var result = await subscriptionService.GetActivePlansAsync(
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Returns the signed-in nurse's current subscription.
    /// </summary>
    /// <response code="200">Current subscription returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an approved nurse.</response>
    /// <response code="404"><c>NURSE_NOT_FOUND</c>: nurse profile was not found.</response>
    [HttpGet("nurse/subscription")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_NOT_FOUND", "The nurse profile was not found.")]
    [ProducesResponseType(typeof(NurseSubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrent(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await subscriptionService.GetCurrentAsync(
            userId,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Returns the signed-in nurse's remaining offer quota for the current period.
    /// </summary>
    /// <response code="200">Quota status returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an approved nurse.</response>
    /// <response code="404"><c>NURSE_NOT_FOUND</c>: nurse profile was not found.</response>
    [HttpGet("nurse/subscription/quota")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_NOT_FOUND", "The nurse profile was not found.")]
    [ProducesResponseType(typeof(QuotaStatus), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetQuota(CancellationToken cancellationToken)
    {
        var profile = await nurseAccessor.RequireApprovedAsync(cancellationToken);

        var quota = await quotaService.GetStatusAsync(
            profile.Id,
            cancellationToken);

        return Ok(quota);
    }

    /// <summary>
    /// Subscribes the signed-in nurse to a paid plan and returns a pending subscription with provider checkout details.
    /// Successful payment activates the subscription.
    /// </summary>
    /// <param name="request">Plan to subscribe to.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="201">Pending subscription and checkout returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: the authenticated user is not an approved nurse.</response>
    /// <response code="404"><c>PLAN_NOT_FOUND</c>: subscription plan was not found.</response>
    /// <response code="409"><c>PLAN_INACTIVE</c>: the plan is not available.</response>
    /// <response code="409"><c>PLAN_IS_FREE</c>: the Free plan is applied automatically.</response>
    /// <response code="409"><c>PAYMENT_PROVIDER_NOT_CONFIGURED</c>: the configured payment provider is not available.</response>
    /// <response code="503"><c>PAYMENT_PROVIDER_ERROR</c>: the payment provider request failed.</response>
    [HttpPost("nurse/subscription")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "PLAN_NOT_FOUND", "The subscription plan was not found.")]
    [ProblemResponseExample(409, "PLAN_INACTIVE", "The subscription plan is not available.")]
    [ProblemResponseExample(409, "PLAN_IS_FREE", "The Free plan is applied automatically and cannot be purchased.")]
    [ProblemResponseExample(409, "PAYMENT_PROVIDER_NOT_CONFIGURED", "The configured payment provider is not available.")]
    [ProblemResponseExample(503, "PAYMENT_PROVIDER_ERROR", "The payment provider request failed.")]
    [ProducesResponseType(typeof(SubscriptionCheckoutResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Subscribe(
        SubscribeRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await paymentService.CreateSubscriptionCheckoutAsync(
            userId,
            request.PlanId,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Cancels the signed-in nurse's pending or active paid subscription.
    /// </summary>
    /// <response code="200">Subscription cancelled.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an approved nurse.</response>
    /// <response code="404"><c>SUBSCRIPTION_NOT_FOUND</c>: no subscription is available to cancel.</response>
    /// <response code="409"><c>CANNOT_CANCEL_FREE_SUBSCRIPTION</c>: the Free plan cannot be cancelled.</response>
    [HttpPost("nurse/subscription/cancel")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "SUBSCRIPTION_NOT_FOUND", "No subscription is available to cancel.")]
    [ProblemResponseExample(409, "CANNOT_CANCEL_FREE_SUBSCRIPTION", "The Free plan cannot be cancelled.")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await subscriptionService.CancelAsync(
            userId,
            cancellationToken);

        return Ok(result);
    }
}
