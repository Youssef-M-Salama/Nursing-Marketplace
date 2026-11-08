namespace NursingMarketplace.Business.Dtos.Admin;

/// <summary>
/// Payload for creating or updating a nursing specialty.
/// </summary>
public sealed class SpecialtyRequest
{
    /// <summary>
    /// Arabic display name (maximum 100 characters).
    /// </summary>
    /// <example>تمريض المسنين</example>
    public string NameAr { get; set; } = string.Empty;

    /// <summary>
    /// English display name (maximum 100 characters).
    /// </summary>
    /// <example>Geriatric Nursing</example>
    public string NameEn { get; set; } = string.Empty;

    /// <summary>
    /// Optional description (maximum 500 characters).
    /// </summary>
    /// <example>Nursing care for elderly patients.</example>
    public string? Description { get; set; }
}

/// <summary>
/// Payload for creating or updating a service and linking it to specialties.
/// </summary>
public sealed class ServiceRequest
{
    /// <summary>
    /// Arabic display name (maximum 100 characters).
    /// </summary>
    /// <example>رعاية المسنين</example>
    public string NameAr { get; set; } = string.Empty;

    /// <summary>
    /// English display name (maximum 100 characters).
    /// </summary>
    /// <example>Elderly Care</example>
    public string NameEn { get; set; } = string.Empty;

    /// <summary>
    /// Identifiers of the specialties this service belongs to. At least one is required.
    /// </summary>
    /// <example>[1, 6]</example>
    public IReadOnlyList<int> SpecialtyIds { get; set; } = [];
}

/// <summary>
/// Activates or deactivates a reference item without deleting it.
/// </summary>
public sealed class SetActiveRequest
{
    /// <summary>
    /// Whether the item should be active and visible in public lists.
    /// </summary>
    /// <example>false</example>
    public bool IsActive { get; set; }
}
