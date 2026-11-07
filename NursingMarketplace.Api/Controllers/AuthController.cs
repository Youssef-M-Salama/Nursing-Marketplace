using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NursingMarketplace.Business.Dtos.Auth;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Authentication, OTP, token, and password-recovery endpoints.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>
    /// Registers a Client or Nurse account and sends a phone verification OTP.
    /// </summary>
    /// <response code="201">Account created; OTP sent.</response>
    /// <response code="400">One or more request fields are invalid.</response>
    /// <response code="409">The phone number or email is already registered.</response>
    /// <response code="429">Too many requests.</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.RegisterAsync(
            request, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Verifies a phone, email, or password-reset OTP.
    /// </summary>
    /// <response code="200">Code accepted.</response>
    /// <response code="400">Invalid request fields, code, or OTP purpose.</response>
    /// <response code="429">Too many requests.</response>
    [HttpPost("verify-otp")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> VerifyOtp(
        VerifyOtpRequest request,
        CancellationToken cancellationToken)
    {
        await authService.VerifyOtpAsync(request, cancellationToken);

        return Ok(new MessageResponse { Message = "Verification successful." });
    }

    /// <summary>
    /// Resends an OTP for the requested purpose.
    /// </summary>
    /// <response code="200">Request accepted. The response does not reveal whether the account exists.</response>
    /// <response code="400">One or more request fields are invalid.</response>
    /// <response code="429">OTP cooldown is active or the rate limit was exceeded.</response>
    [HttpPost("resend-otp")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ResendOtp(
        ResendOtpRequest request,
        CancellationToken cancellationToken)
    {
        await authService.ResendOtpAsync(request, cancellationToken);

        return Ok(new MessageResponse
        {
            Message = "If the account exists, a code has been sent."
        });
    }

    /// <summary>
    /// Signs in with a phone number or email and returns JWT access and refresh tokens.
    /// </summary>
    /// <response code="200">Login successful.</response>
    /// <response code="400">One or more request fields are invalid.</response>
    /// <response code="401">Invalid credentials.</response>
    /// <response code="403">Account is not verified or has been deactivated.</response>
    /// <response code="423">Account is temporarily locked.</response>
    /// <response code="429">Too many requests.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status423Locked)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(
            request, ClientIp(), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Rotates a refresh token and returns a new access/refresh token pair.
    /// </summary>
    /// <response code="200">Tokens rotated.</response>
    /// <response code="401">Refresh token is missing, invalid, revoked, or expired.</response>
    /// <response code="403">Account has been deactivated.</response>
    /// <response code="429">Too many requests.</response>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Refresh(
        RefreshRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.RefreshAsync(
            request, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Revokes a refresh token. Requires a valid access token.
    /// </summary>
    /// <response code="204">Logout completed. The operation is idempotent.</response>
    /// <response code="401">Access token is missing or invalid.</response>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(
        LogoutRequest request,
        CancellationToken cancellationToken)
    {
        await authService.LogoutAsync(request, cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Starts password recovery by sending a reset OTP when the account exists.
    /// </summary>
    /// <response code="200">Request accepted. The response does not reveal whether the account exists.</response>
    /// <response code="400">One or more request fields are invalid.</response>
    /// <response code="429">Too many requests.</response>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await authService.ForgotPasswordAsync(request, cancellationToken);

        return Ok(new MessageResponse
        {
            Message = "If the account exists, a reset code has been sent."
        });
    }

    /// <summary>
    /// Resets the password with a valid reset OTP and revokes all refresh tokens.
    /// </summary>
    /// <response code="200">Password reset.</response>
    /// <response code="400">Invalid fields, OTP, or replacement password.</response>
    /// <response code="429">Too many requests.</response>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await authService.ResetPasswordAsync(
            request, ClientIp(), cancellationToken);

        return Ok(new MessageResponse { Message = "Password has been reset." });
    }

    private string? ClientIp()
        => HttpContext.Connection.RemoteIpAddress?.ToString();
}
