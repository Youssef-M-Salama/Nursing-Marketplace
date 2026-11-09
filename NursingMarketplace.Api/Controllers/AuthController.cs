using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NursingMarketplace.Api.Swagger;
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
    /// <response code="400"><c>VALIDATION_ERROR</c>, <c>USER_CREATE_FAILED</c>, or <c>USER_ROLE_FAILED</c>.</response>
    /// <response code="409"><c>USER_EXISTS</c>: the phone number or email is already registered.</response>
    /// <response code="429"><c>RATE_LIMITED</c>: too many requests.</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "phone", "fullName", "password", "email", "role" })]
    [ProblemResponseExample(400, "USER_CREATE_FAILED", "User creation failed.")]
    [ProblemResponseExample(400, "USER_ROLE_FAILED", "User role assignment failed.")]
    [ProblemResponseExample(
        409,
        "USER_EXISTS",
        "An account with these details already exists.",
        Fields = new[] { "phone", "email" })]
    [ProblemResponseExample(429, "RATE_LIMITED", "Too many requests.")]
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
    /// <response code="400"><c>VALIDATION_ERROR</c>, <c>OTP_INVALID</c>, <c>OTP_NOT_FOUND</c>, <c>OTP_EXPIRED</c>, <c>OTP_MAX_ATTEMPTS</c>, or <c>USER_UPDATE_FAILED</c>.</response>
    /// <response code="429"><c>RATE_LIMITED</c>: too many requests.</response>
    [HttpPost("verify-otp")]
    [AllowAnonymous]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "phone", "code", "purpose" })]
    [ProblemResponseExample(400, "OTP_INVALID", "The verification code is incorrect.")]
    [ProblemResponseExample(400, "OTP_NOT_FOUND", "No active verification code was found.")]
    [ProblemResponseExample(400, "OTP_EXPIRED", "The verification code has expired.")]
    [ProblemResponseExample(
        400,
        "OTP_MAX_ATTEMPTS",
        "The verification code is no longer valid. Request a new one.")]
    [ProblemResponseExample(400, "USER_UPDATE_FAILED", "User update failed.")]
    [ProblemResponseExample(429, "RATE_LIMITED", "Too many requests.")]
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
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields are invalid.</response>
    /// <response code="429"><c>OTP_COOLDOWN</c> or <c>RATE_LIMITED</c>.</response>
    [HttpPost("resend-otp")]
    [AllowAnonymous]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "phone", "purpose" })]
    [ProblemResponseExample(429, "OTP_COOLDOWN", "Please wait before requesting another code.")]
    [ProblemResponseExample(429, "RATE_LIMITED", "Too many requests.")]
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
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields are invalid.</response>
    /// <response code="401"><c>INVALID_CREDENTIALS</c>: invalid phone/email or password.</response>
    /// <response code="403"><c>ACCOUNT_INACTIVE</c> or <c>ACCOUNT_NOT_VERIFIED</c>.</response>
    /// <response code="423"><c>ACCOUNT_LOCKED</c>: the account is temporarily locked.</response>
    /// <response code="429"><c>RATE_LIMITED</c>: too many requests.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "phoneOrEmail", "password" })]
    [ProblemResponseExample(401, "INVALID_CREDENTIALS", "Invalid phone/email or password.")]
    [ProblemResponseExample(403, "ACCOUNT_INACTIVE", "This account has been deactivated.")]
    [ProblemResponseExample(
        403,
        "ACCOUNT_NOT_VERIFIED",
        "Verify your phone number before logging in.")]
    [ProblemResponseExample(
        423,
        "ACCOUNT_LOCKED",
        "Too many failed attempts. The account is temporarily locked.")]
    [ProblemResponseExample(429, "RATE_LIMITED", "Too many requests.")]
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
    /// <response code="400"><c>VALIDATION_ERROR</c>: the request body is invalid.</response>
    /// <response code="401"><c>INVALID_REFRESH_TOKEN</c>, <c>REFRESH_TOKEN_REVOKED</c>, or <c>REFRESH_TOKEN_EXPIRED</c>.</response>
    /// <response code="403"><c>ACCOUNT_INACTIVE</c>: the account has been deactivated.</response>
    /// <response code="429"><c>RATE_LIMITED</c>: too many requests.</response>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "refreshToken" })]
    [ProblemResponseExample(401, "INVALID_REFRESH_TOKEN", "The refresh token is invalid.")]
    [ProblemResponseExample(401, "REFRESH_TOKEN_REVOKED", "The refresh token has been revoked.")]
    [ProblemResponseExample(401, "REFRESH_TOKEN_EXPIRED", "The refresh token has expired.")]
    [ProblemResponseExample(403, "ACCOUNT_INACTIVE", "This account has been deactivated.")]
    [ProblemResponseExample(429, "RATE_LIMITED", "Too many requests.")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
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
    /// <response code="400"><c>VALIDATION_ERROR</c>: the request body is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="429"><c>RATE_LIMITED</c>: too many requests.</response>
    [HttpPost("logout")]
    [Authorize]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "refreshToken" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(429, "RATE_LIMITED", "Too many requests.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status429TooManyRequests)]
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
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields are invalid.</response>
    /// <response code="429"><c>RATE_LIMITED</c>: too many requests.</response>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "phone" })]
    [ProblemResponseExample(429, "RATE_LIMITED", "Too many requests.")]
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
    /// <response code="400"><c>VALIDATION_ERROR</c>, <c>OTP_INVALID</c>, <c>OTP_NOT_FOUND</c>, <c>OTP_EXPIRED</c>, <c>OTP_MAX_ATTEMPTS</c>, or <c>PASSWORD_INVALID</c>.</response>
    /// <response code="429"><c>RATE_LIMITED</c>: too many requests.</response>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "phone", "code", "newPassword" })]
    [ProblemResponseExample(400, "OTP_INVALID", "The verification code is incorrect.")]
    [ProblemResponseExample(400, "OTP_NOT_FOUND", "No active verification code was found.")]
    [ProblemResponseExample(400, "OTP_EXPIRED", "The verification code has expired.")]
    [ProblemResponseExample(
        400,
        "OTP_MAX_ATTEMPTS",
        "The verification code is no longer valid. Request a new one.")]
    [ProblemResponseExample(400, "PASSWORD_INVALID", "Password reset failed.")]
    [ProblemResponseExample(429, "RATE_LIMITED", "Too many requests.")]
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
