using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    /// <response code="401">Access token is missing or invalid.</response>
    /// <response code="404">User account was not found.</response>
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        if (userId is null)
        {
            return Unauthorized();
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
    /// <response code="400">One or more request fields are invalid.</response>
    /// <response code="401">Access token is missing or invalid.</response>
    /// <response code="404">User account was not found.</response>
    /// <response code="409">The new email address is already in use.</response>
    [HttpPut("me")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateMe(
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await accountService.UpdateMeAsync(
            userId.Value, request, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Deactivates the authenticated user and revokes all active refresh tokens.
    /// </summary>
    /// <response code="204">Account deactivated.</response>
    /// <response code="401">Access token is missing or invalid.</response>
    /// <response code="404">User account was not found.</response>
    [HttpDelete("me")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        if (userId is null)
        {
            return Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        await accountService.DeactivateAsync(
            userId.Value, ipAddress, cancellationToken);

        return NoContent();
    }
}
