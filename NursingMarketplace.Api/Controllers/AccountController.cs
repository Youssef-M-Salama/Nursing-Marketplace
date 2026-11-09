using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Dtos.Account;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Endpoints for the authenticated user's own account.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/account")]
public sealed class AccountController(
    IAccountService accountService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Returns the authenticated user's profile.
    /// </summary>
    /// <response code="200">Profile returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="404"><c>USER_NOT_FOUND</c>: user account was not found.</response>
    [HttpGet("me")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(404, "USER_NOT_FOUND", "User was not found.")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        if (userId is null)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await accountService.GetMeAsync(
            userId.Value, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Updates the authenticated user's name, email, and preferred language.
    /// Omitting <c>email</c> keeps the current value; sending an empty string clears it.
    /// </summary>
    /// <response code="200">Profile updated. An email-change OTP is sent when the email changes.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c> or <c>USER_UPDATE_FAILED</c>.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="404"><c>USER_NOT_FOUND</c>: user account was not found.</response>
    /// <response code="409"><c>USER_EXISTS</c>: the new email address is already in use.</response>
    /// <response code="429"><c>OTP_COOLDOWN</c>: wait before requesting another email-change code.</response>
    [HttpPut("me")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "fullName", "email", "preferredLanguage" })]
    [ProblemResponseExample(400, "USER_UPDATE_FAILED", "User update failed.")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(404, "USER_NOT_FOUND", "User was not found.")]
    [ProblemResponseExample(
        409,
        "USER_EXISTS",
        "An account with this email address already exists.",
        Fields = new[] { "email" })]
    [ProblemResponseExample(429, "OTP_COOLDOWN", "Please wait before requesting another code.")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> UpdateMe(
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        if (userId is null)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await accountService.UpdateMeAsync(
            userId.Value, request, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Deactivates the authenticated user and revokes all active refresh tokens.
    /// </summary>
    /// <response code="204">Account deactivated.</response>
    /// <response code="400"><c>USER_UPDATE_FAILED</c>: the account could not be updated.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="404"><c>USER_NOT_FOUND</c>: user account was not found.</response>
    [HttpDelete("me")]
    [ProblemResponseExample(400, "USER_UPDATE_FAILED", "User update failed.")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(404, "USER_NOT_FOUND", "User was not found.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        if (userId is null)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        await accountService.DeactivateAsync(
            userId.Value, ipAddress, cancellationToken);

        return NoContent();
    }
}
