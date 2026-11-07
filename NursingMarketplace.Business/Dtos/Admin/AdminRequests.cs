namespace NursingMarketplace.Business.Dtos.Admin;

/// <summary>
/// Payload for creating an admin account. Admin accounts are created active and pre-verified.
/// </summary>
public sealed class CreateAdminRequest
{
    /// <summary>
    /// Admin's full display name (maximum 150 characters).
    /// </summary>
    /// <example>Mona Hassan</example>
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Phone number in international E.164 format. Egyptian local numbers are normalized to <c>+20</c>.
    /// </summary>
    /// <example>+201000000002</example>
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Required unique email address.
    /// </summary>
    /// <example>mona@example.com</example>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Password with a minimum length of 8 characters.
    /// </summary>
    /// <example>password123</example>
    public string Password { get; set; } = string.Empty;
}
