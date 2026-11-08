namespace NursingMarketplace.Business.Dtos.Admin;

/// <summary>
/// Governorate reference row including its activation state.
/// </summary>
public sealed class AdminGovernorateResponse
{
    /// <summary>
    /// Governorate identifier.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Arabic display name.
    /// </summary>
    public string NameAr { get; init; } = string.Empty;

    /// <summary>
    /// English display name.
    /// </summary>
    public string NameEn { get; init; } = string.Empty;

    /// <summary>
    /// Whether the governorate is active and visible in public lists.
    /// </summary>
    public bool IsActive { get; init; }
}

/// <summary>
/// City reference row including its activation state.
/// </summary>
public sealed class AdminCityResponse
{
    /// <summary>
    /// City identifier.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Parent governorate identifier.
    /// </summary>
    public int GovernorateId { get; init; }

    /// <summary>
    /// Arabic display name.
    /// </summary>
    public string NameAr { get; init; } = string.Empty;

    /// <summary>
    /// English display name.
    /// </summary>
    public string NameEn { get; init; } = string.Empty;

    /// <summary>
    /// Whether the city is active and visible in public lists.
    /// </summary>
    public bool IsActive { get; init; }
}

/// <summary>
/// Specialty reference row including its activation state.
/// </summary>
public sealed class AdminSpecialtyResponse
{
    /// <summary>
    /// Specialty identifier.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Arabic display name.
    /// </summary>
    public string NameAr { get; init; } = string.Empty;

    /// <summary>
    /// English display name.
    /// </summary>
    public string NameEn { get; init; } = string.Empty;

    /// <summary>
    /// Optional description.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Whether the specialty is active and visible in public lists.
    /// </summary>
    public bool IsActive { get; init; }
}

/// <summary>
/// Service reference row including its linked specialties and activation state.
/// </summary>
public sealed class AdminServiceResponse
{
    /// <summary>
    /// Service identifier.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Arabic display name.
    /// </summary>
    public string NameAr { get; init; } = string.Empty;

    /// <summary>
    /// English display name.
    /// </summary>
    public string NameEn { get; init; } = string.Empty;

    /// <summary>
    /// Whether the service is active and visible in public lists.
    /// </summary>
    public bool IsActive { get; init; }

    /// <summary>
    /// Identifiers of every linked specialty, active or not.
    /// </summary>
    public IReadOnlyList<int> SpecialtyIds { get; init; } = [];
}
