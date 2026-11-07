using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Dtos.Auth;

/// <summary>
/// Registration payload for a new Client or Nurse account.
/// </summary>
public sealed class RegisterRequest
{
    /// <summary>
    /// Account role. Allowed values: <c>Client</c> or <c>Nurse</c>.
    /// </summary>
    /// <example>Client</example>
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// User's full display name (maximum 150 characters).
    /// </summary>
    /// <example>Nour Ahmed</example>
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Phone number in international E.164 format. Egyptian local numbers are normalized to <c>+20</c>.
    /// </summary>
    /// <example>+201000000001</example>
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Optional email address. It must be unique when supplied.
    /// </summary>
    /// <example>nour@example.com</example>
    public string? Email { get; set; }

    /// <summary>
    /// Password with a minimum length of 8 characters.
    /// </summary>
    /// <example>password123</example>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Optional preferred language. Allowed values: <c>ar</c> or <c>en</c>. Defaults to <c>ar</c>.
    /// </summary>
    /// <example>en</example>
    public string? PreferredLanguage { get; set; }
}

/// <summary>
/// Result of a successful registration.
/// </summary>
public sealed class RegisterResponse
{
    /// <summary>
    /// Identifier of the newly created user.
    /// </summary>
    public Guid UserId { get; init; }

    /// <summary>
    /// Indicates whether a phone verification OTP was sent.
    /// </summary>
    public bool OtpSent { get; init; }

    /// <summary>
    /// Human-readable result message.
    /// </summary>
    public string Message { get; init; } = string.Empty;
}

/// <summary>
/// OTP verification payload.
/// </summary>
public sealed class VerifyOtpRequest
{
    /// <summary>
    /// Phone number that owns the OTP.
    /// </summary>
    /// <example>+201000000001</example>
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Six-digit verification code.
    /// </summary>
    /// <example>123456</example>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// OTP purpose. Allowed values: <c>VerifyPhone</c>, <c>VerifyEmail</c>, or <c>ResetPassword</c>.
    /// </summary>
    /// <example>VerifyPhone</example>
    public OtpPurpose Purpose { get; set; }
}

/// <summary>
/// Request a new OTP for a phone number.
/// </summary>
public sealed class ResendOtpRequest
{
    /// <summary>
    /// Phone number that owns the OTP.
    /// </summary>
    /// <example>+201000000001</example>
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// OTP purpose. Allowed values: <c>VerifyPhone</c>, <c>VerifyEmail</c>, or <c>ResetPassword</c>.
    /// </summary>
    /// <example>VerifyPhone</example>
    public OtpPurpose Purpose { get; set; }
}

/// <summary>
/// Login payload.
/// </summary>
public sealed class LoginRequest
{
    /// <summary>
    /// Registered phone number or email address.
    /// </summary>
    /// <example>+201000000001</example>
    public string PhoneOrEmail { get; set; } = string.Empty;

    /// <summary>
    /// Account password.
    /// </summary>
    /// <example>password123</example>
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Refresh-token rotation payload.
/// </summary>
public sealed class RefreshRequest
{
    /// <summary>
    /// Current refresh token returned by login or a previous refresh.
    /// </summary>
    public string RefreshToken { get; set; } = string.Empty;
}

/// <summary>
/// Logout payload.
/// </summary>
public sealed class LogoutRequest
{
    /// <summary>
    /// Optional refresh token to revoke. Logout is idempotent when it is omitted.
    /// </summary>
    public string? RefreshToken { get; set; }
}

/// <summary>
/// Password recovery request.
/// </summary>
public sealed class ForgotPasswordRequest
{
    /// <summary>
    /// Registered phone number.
    /// </summary>
    /// <example>+201000000001</example>
    public string Phone { get; set; } = string.Empty;
}

/// <summary>
/// Password reset payload.
/// </summary>
public sealed class ResetPasswordRequest
{
    /// <summary>
    /// Registered phone number.
    /// </summary>
    /// <example>+201000000001</example>
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Six-digit password-reset code.
    /// </summary>
    /// <example>123456</example>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// New password with a minimum length of 8 characters.
    /// </summary>
    /// <example>newpassword123</example>
    public string NewPassword { get; set; } = string.Empty;
}

/// <summary>
/// Access and refresh tokens returned by login or refresh.
/// </summary>
public sealed class TokenResponse
{
    /// <summary>
    /// JWT access token for the <c>Authorization: Bearer</c> header.
    /// </summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// Opaque refresh token. Store it securely and send it to <c>/auth/refresh</c>.
    /// </summary>
    public string RefreshToken { get; set; } = string.Empty;

    /// <summary>
    /// UTC expiry time of the access token.
    /// </summary>
    public DateTime AccessTokenExpiresAt { get; set; }

    /// <summary>
    /// Token scheme. Always <c>Bearer</c>.
    /// </summary>
    /// <example>Bearer</example>
    public string TokenType { get; set; } = "Bearer";
}
