using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Subscription;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Admin-only management of subscription plans.
/// </summary>
[ApiController]
[Authorize(Policy = AppPolicies.RequireAdmin)]
[Route("api/v1/admin/subscription-plans")]
public sealed class AdminPlansController(
    ISubscriptionService subscriptionService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Lists every subscription plan, including inactive and Free plans.
    /// </summary>
    /// <response code="200">Subscription plans returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    [HttpGet]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(IReadOnlyList<AdminSubscriptionPlanResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var result = await subscriptionService.GetPlansForAdminAsync(
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Creates a subscription plan.
    /// </summary>
    /// <response code="201">Subscription plan created.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    [HttpPost]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "name", "price", "durationDays", "offerQuota", "quotaPeriod" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(AdminSubscriptionPlanResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        SubscriptionPlanRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await subscriptionService.CreatePlanAsync(
            request,
            actorId,
            ipAddress,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Updates a subscription plan. Existing subscriptions keep their snapshot terms.
    /// </summary>
    /// <param name="id">Subscription plan identifier.</param>
    /// <param name="request">Updated plan values.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Subscription plan updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>PLAN_NOT_FOUND</c>: subscription plan was not found.</response>
    [HttpPut("{id:int}")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "name", "price", "durationDays", "offerQuota", "quotaPeriod" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "PLAN_NOT_FOUND", "The subscription plan was not found.")]
    [ProducesResponseType(
        typeof(AdminSubscriptionPlanResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int id,
        SubscriptionPlanRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await subscriptionService.UpdatePlanAsync(
            id,
            request,
            actorId,
            ipAddress,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Activates or deactivates a subscription plan.
    /// </summary>
    /// <param name="id">Subscription plan identifier.</param>
    /// <param name="request">Activation payload.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Subscription plan status updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the request body is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>PLAN_NOT_FOUND</c>: subscription plan was not found.</response>
    [HttpPatch("{id:int}/active")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "isActive" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "PLAN_NOT_FOUND", "The subscription plan was not found.")]
    [ProducesResponseType(
        typeof(AdminSubscriptionPlanResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetActive(
        int id,
        SetActiveRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await subscriptionService.SetPlanActiveAsync(
            id,
            request.IsActive,
            actorId,
            ipAddress,
            cancellationToken);

        return Ok(result);
    }
}
