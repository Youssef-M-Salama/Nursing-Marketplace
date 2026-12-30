using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Admin-only platform settings endpoints.
/// </summary>
[ApiController]
[Authorize(Policy = AppPolicies.RequireAdmin)]
[Route("api/v1/admin/settings")]
public sealed class AdminSettingsController(
    IAdminSettingsService adminSettingsService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Returns platform settings including commission, cancellation, expiry, chat, and quota configuration.
    /// </summary>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Settings returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    [HttpGet]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(typeof(AdminSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await adminSettingsService.GetAsync(cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Updates one or more platform settings. Omitted fields are left unchanged.
    /// </summary>
    /// <param name="request">Settings to update.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Settings updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more settings are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    [HttpPut]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[]
        {
            "commissionPercent",
            "requestExpiryHoursBeforeStart",
            "bookingAutoConfirmHours",
            "bookingFreeCancelHours",
            "chatReadOnlyAfterDays",
            "quotaTimeZone"
        })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(typeof(AdminSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(
        UpdateAdminSettingsRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await adminSettingsService.UpdateAsync(
            request,
            actorId,
            ipAddress,
            cancellationToken);

        return Ok(result);
    }
}
