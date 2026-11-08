namespace NursingMarketplace.Business.Dtos.Admin;

/// <summary>
/// Filters and paging for the admin user directory.
/// </summary>
public sealed class AdminUserQuery
{
    /// <summary>
    /// Optional text matched against full name, phone number, and email.
    /// </summary>
    /// <example>nour</example>
    public string? Search { get; set; }

    /// <summary>
    /// Optional role filter. Allowed values: <c>Client</c>, <c>Nurse</c>, or <c>Admin</c>.
    /// </summary>
    /// <example>Nurse</example>
    public string? Role { get; set; }

    /// <summary>
    /// Optional active-state filter.
    /// </summary>
    public bool? IsActive { get; set; }

    /// <summary>
    /// One-based page number. Values below 1 are treated as 1.
    /// </summary>
    /// <example>1</example>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Page size. Defaults to 20 and is capped at 50.
    /// </summary>
    /// <example>20</example>
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Admin user directory row.
/// </summary>
public sealed class AdminUserListItemResponse
{
    /// <summary>
    /// User identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Full display name.
    /// </summary>
    public string FullName { get; init; } = string.Empty;

    /// <summary>
    /// Phone number used to sign in.
    /// </summary>
    public string? PhoneNumber { get; init; }

    /// <summary>
    /// Optional email address.
    /// </summary>
    public string? Email { get; init; }

    /// <summary>
    /// Role assigned to the user.
    /// </summary>
    /// <example>Nurse</example>
    public string Role { get; init; } = string.Empty;

    /// <summary>
    /// Whether the account can sign in.
    /// </summary>
    public bool IsActive { get; init; }

    /// <summary>
    /// Whether the phone number is verified.
    /// </summary>
    public bool IsPhoneVerified { get; init; }

    /// <summary>
    /// Whether the email address is verified.
    /// </summary>
    public bool IsEmailVerified { get; init; }

    /// <summary>
    /// Preferred UI language.
    /// </summary>
    /// <example>ar</example>
    public string PreferredLanguage { get; init; } = string.Empty;

    /// <summary>
    /// Creation timestamp in UTC.
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// Last update timestamp in UTC.
    /// </summary>
    public DateTime? UpdatedAt { get; init; }
}
