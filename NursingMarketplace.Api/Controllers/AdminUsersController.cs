using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Account;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Admin-only user directory and account management endpoints.
/// </summary>
[ApiController]
[Authorize(Policy = AppPolicies.RequireAdmin)]
[Route("api/v1/admin/users")]
public sealed class AdminUsersController(
    IAdminUserService adminUserService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Lists users with optional search, role, and active-state filters.
    /// </summary>
    /// <response code="200">Paginated user list returned.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more query parameters are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    [HttpGet]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "page", "pageSize", "search", "role", "isActive" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(PagedResponse<AdminUserListItemResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromQuery] AdminUserQuery query,
        CancellationToken cancellationToken)
    {
        var result = await adminUserService.GetUsersAsync(
            query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Returns a single user profile by identifier.
    /// </summary>
    /// <response code="200">User profile returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>USER_NOT_FOUND</c>: user account was not found.</response>
    [HttpGet("{id:guid}")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "USER_NOT_FOUND", "User was not found.")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await adminUserService.GetUserAsync(
            id, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Activates a user account so it can sign in again.
    /// </summary>
    /// <response code="200">Account activated.</response>
    /// <response code="400"><c>USER_UPDATE_FAILED</c>: the account could not be updated.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>USER_NOT_FOUND</c>: user account was not found.</response>
    [HttpPost("{id:guid}/activate")]
    [ProblemResponseExample(400, "USER_UPDATE_FAILED", "User update failed.")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "USER_NOT_FOUND", "User was not found.")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await SetActiveAsync(id, true, cancellationToken);
    }

    /// <summary>
    /// Deactivates a user account, revokes refresh tokens, and blocks sign-in.
    /// Administrators cannot deactivate their own account.
    /// </summary>
    /// <response code="200">Account deactivated.</response>
    /// <response code="400"><c>USER_UPDATE_FAILED</c>: the account could not be updated.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c> or <c>CANNOT_DEACTIVATE_SELF</c>.</response>
    /// <response code="404"><c>USER_NOT_FOUND</c>: user account was not found.</response>
    [HttpPost("{id:guid}/deactivate")]
    [ProblemResponseExample(400, "USER_UPDATE_FAILED", "User update failed.")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(
        403,
        "CANNOT_DEACTIVATE_SELF",
        "Administrators cannot deactivate their own account.")]
    [ProblemResponseExample(404, "USER_NOT_FOUND", "User was not found.")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await SetActiveAsync(id, false, cancellationToken);
    }

    private async Task<IActionResult> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await adminUserService.SetUserActiveAsync(
            id, isActive, actorId, ipAddress, cancellationToken);

        return Ok(result);
    }
}
