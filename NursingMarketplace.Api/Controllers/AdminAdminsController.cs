using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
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
    /// <response code="400"><c>VALIDATION_ERROR</c>, <c>USER_CREATE_FAILED</c>, or <c>USER_ROLE_FAILED</c>.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="409"><c>USER_EXISTS</c>: the phone number or email is already registered.</response>
    [HttpPost]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "role", "fullName", "phone", "email", "password" })]
    [ProblemResponseExample(400, "USER_CREATE_FAILED", "User creation failed.")]
    [ProblemResponseExample(400, "USER_ROLE_FAILED", "User role assignment failed.")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(
        409,
        "USER_EXISTS",
        "An account with these details already exists.",
        Fields = new[] { "phone", "email" })]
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
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await adminUserService.CreateAdminAsync(
            request, actorId.Value, ipAddress, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }
}
