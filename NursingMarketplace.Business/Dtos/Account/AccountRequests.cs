namespace NursingMarketplace.Business.Dtos.Account;

/// <summary>
/// Account profile returned by account and admin user endpoints.
/// </summary>
public sealed class UserProfileResponse
{
    /// <summary>
    /// User identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// User's full display name.
    /// </summary>
    public string FullName { get; init; } = string.Empty;

    /// <summary>
    /// Email address, or <c>null</c> when no email is set.
    /// </summary>
    public string? Email { get; init; }

    /// <summary>
    /// Phone number in E.164 format.
    /// </summary>
    /// <example>+201000000001</example>
    public string PhoneNumber { get; init; } = string.Empty;

    /// <summary>
    /// Account role. Allowed values: <c>Client</c>, <c>Nurse</c>, or <c>Admin</c>.
    /// </summary>
    /// <example>Client</example>
    public string Role { get; init; } = string.Empty;

    /// <summary>
    /// Whether the account can sign in.
    /// </summary>
    public bool IsActive { get; init; }

    /// <summary>
    /// Whether the phone number has been verified.
    /// </summary>
    public bool IsPhoneVerified { get; init; }

    /// <summary>
    /// Whether the email address has been verified.
    /// </summary>
    public bool IsEmailVerified { get; init; }

    /// <summary>
    /// Preferred UI language. Either <c>ar</c> or <c>en</c>.
    /// </summary>
    /// <example>ar</example>
    public string PreferredLanguage { get; init; } = "ar";

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// UTC last-update timestamp, or <c>null</c> if never updated.
    /// </summary>
    public DateTime? UpdatedAt { get; init; }
}

/// <summary>
/// Editable profile fields.
/// </summary>
public sealed class UpdateProfileRequest
{
    /// <summary>
    /// User's full display name (maximum 150 characters).
    /// </summary>
    /// <example>Nour Ahmed</example>
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// New email address. Omit the property to keep the current email; send an empty string to clear it.
    /// </summary>
    /// <example>nour@example.com</example>
    public string? Email { get; set; }

    /// <summary>
    /// Preferred language. Allowed values: <c>ar</c> or <c>en</c>.
    /// </summary>
    /// <example>en</example>
    public string? PreferredLanguage { get; set; }
}
