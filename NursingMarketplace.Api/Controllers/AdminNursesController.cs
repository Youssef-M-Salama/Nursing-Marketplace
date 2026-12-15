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
/// Admin-only nurse verification queue and review transitions.
/// </summary>
[ApiController]
[Authorize(Policy = AppPolicies.RequireAdmin)]
[Route("api/v1/admin/nurses")]
public sealed class AdminNursesController(
    INurseVerificationService nurseVerificationService,
    ISubscriptionService subscriptionService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Lists nurse profiles with an optional status filter.
    /// </summary>
    /// <response code="200">Paginated nurse list returned.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: query parameters are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    [HttpGet]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "status", "page", "pageSize" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(PagedResponse<AdminNurseListItemResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromQuery] AdminNurseQuery query,
        CancellationToken cancellationToken)
    {
        var result = await nurseVerificationService.GetNursesAsync(
            query,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Returns a nurse profile with documents and configuration.
    /// </summary>
    /// <response code="200">Nurse profile returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>NURSE_NOT_FOUND</c>: nurse profile was not found.</response>
    [HttpGet("{id:guid}")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_NOT_FOUND", "The nurse profile was not found.")]
    [ProducesResponseType(typeof(AdminNurseDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await nurseVerificationService.GetNurseAsync(
            id,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Moves a pending nurse profile into UnderReview.
    /// </summary>
    /// <response code="200">Review started.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>NURSE_NOT_FOUND</c>: nurse profile was not found.</response>
    /// <response code="409"><c>NURSE_INVALID_STATUS</c>: the transition is not allowed.</response>
    [HttpPost("{id:guid}/start-review")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_NOT_FOUND", "The nurse profile was not found.")]
    [ProblemResponseExample(
        409,
        "NURSE_INVALID_STATUS",
        "A nurse profile with status 'Draft' cannot start the review.")]
    [ProducesResponseType(typeof(AdminNurseDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public Task<IActionResult> StartReview(
        Guid id,
        CancellationToken cancellationToken)
        => TransitionAsync(
            id,
            (actorId, ipAddress) => nurseVerificationService.StartReviewAsync(
                id,
                actorId,
                ipAddress,
                cancellationToken));

    /// <summary>
    /// Approves a nurse profile that is under review.
    /// </summary>
    /// <response code="200">Nurse approved.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>NURSE_NOT_FOUND</c>: nurse profile was not found.</response>
    /// <response code="409"><c>NURSE_INVALID_STATUS</c>: the transition is not allowed.</response>
    [HttpPost("{id:guid}/approve")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_NOT_FOUND", "The nurse profile was not found.")]
    [ProblemResponseExample(
        409,
        "NURSE_INVALID_STATUS",
        "A nurse profile with status 'Pending' cannot approve the profile.")]
    [ProducesResponseType(typeof(AdminNurseDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public Task<IActionResult> Approve(
        Guid id,
        CancellationToken cancellationToken)
        => TransitionAsync(
            id,
            (actorId, ipAddress) => nurseVerificationService.ApproveAsync(
                id,
                actorId,
                ipAddress,
                cancellationToken));

    /// <summary>
    /// Rejects a nurse profile under review with a mandatory reason.
    /// </summary>
    /// <response code="200">Nurse rejected.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the reason is missing or too long.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>NURSE_NOT_FOUND</c>: nurse profile was not found.</response>
    /// <response code="409"><c>NURSE_INVALID_STATUS</c>: the transition is not allowed.</response>
    [HttpPost("{id:guid}/reject")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "reason" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_NOT_FOUND", "The nurse profile was not found.")]
    [ProblemResponseExample(
        409,
        "NURSE_INVALID_STATUS",
        "A nurse profile with status 'Approved' cannot reject the profile.")]
    [ProducesResponseType(typeof(AdminNurseDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reject(
        Guid id,
        RejectNurseRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await nurseVerificationService.RejectAsync(
            id,
            request.Reason,
            actorId,
            ipAddress,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Suspends an approved nurse profile with a mandatory reason.
    /// </summary>
    /// <response code="200">Nurse suspended.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the reason is missing or too long.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>NURSE_NOT_FOUND</c>: nurse profile was not found.</response>
    /// <response code="409"><c>NURSE_INVALID_STATUS</c>: the transition is not allowed.</response>
    [HttpPost("{id:guid}/suspend")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "reason" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_NOT_FOUND", "The nurse profile was not found.")]
    [ProblemResponseExample(
        409,
        "NURSE_INVALID_STATUS",
        "A nurse profile with status 'UnderReview' cannot suspend the profile.")]
    [ProducesResponseType(typeof(AdminNurseDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Suspend(
        Guid id,
        SuspendNurseRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await nurseVerificationService.SuspendAsync(
            id,
            request.Reason,
            actorId,
            ipAddress,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Reinstates a suspended nurse profile.
    /// </summary>
    /// <response code="200">Nurse reinstated.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>NURSE_NOT_FOUND</c>: nurse profile was not found.</response>
    /// <response code="409"><c>NURSE_INVALID_STATUS</c>: the transition is not allowed.</response>
    [HttpPost("{id:guid}/unsuspend")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_NOT_FOUND", "The nurse profile was not found.")]
    [ProblemResponseExample(
        409,
        "NURSE_INVALID_STATUS",
        "A nurse profile with status 'Approved' cannot unsuspend the profile.")]
    [ProducesResponseType(typeof(AdminNurseDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public Task<IActionResult> Unsuspend(
        Guid id,
        CancellationToken cancellationToken)
        => TransitionAsync(
            id,
            (actorId, ipAddress) => nurseVerificationService.UnsuspendAsync(
                id,
                actorId,
                ipAddress,
                cancellationToken));

    /// <summary>
    /// Grants a subscription plan to a nurse manually. Audit logged.
    /// </summary>
    /// <param name="id">Nurse profile identifier.</param>
    /// <param name="request">Plan to grant.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Subscription granted.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>NURSE_NOT_FOUND</c>: nurse profile was not found.</response>
    /// <response code="404"><c>PLAN_NOT_FOUND</c>: subscription plan was not found.</response>
    [HttpPost("{id:guid}/subscription")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_NOT_FOUND", "The nurse profile was not found.")]
    [ProblemResponseExample(404, "PLAN_NOT_FOUND", "The subscription plan was not found.")]
    [ProducesResponseType(typeof(NurseSubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GrantSubscription(
        Guid id,
        GrantSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await subscriptionService.GrantAsync(
            id,
            request.PlanId,
            actorId,
            ipAddress,
            cancellationToken);

        return Ok(result);
    }

    private async Task<IActionResult> TransitionAsync(
        Guid id,
        Func<Guid, string?, Task<AdminNurseDetailResponse>> transition)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await transition(actorId, ipAddress);

        return Ok(result);
    }
}
