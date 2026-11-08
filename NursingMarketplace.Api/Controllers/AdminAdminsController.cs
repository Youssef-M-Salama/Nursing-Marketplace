using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Account;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Admin-only user management endpoints.
/// </summary>
[ApiController]
[Authorize(Policy = AppPolicies.RequireAdmin)]
[Route("api/v1/admin/admins")]
public sealed class AdminAdminsController(
    IAdminUserService adminUserService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Creates an active, pre-verified admin account.
    /// </summary>
    /// <response code="201">Admin account created.</response>
    /// <response code="400">One or more request fields are invalid.</response>
    /// <response code="401">Access token is missing or invalid.</response>
    /// <response code="403">Authenticated user is not an admin.</response>
    /// <response code="409">The phone number or email is already registered.</response>
    [HttpPost]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        CreateAdminRequest request,
        CancellationToken cancellationToken)
    {
        var actorId = currentUser.UserId;

        if (actorId is null)
        {
            return Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await adminUserService.CreateAdminAsync(
            request, actorId.Value, ipAddress, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }
}
