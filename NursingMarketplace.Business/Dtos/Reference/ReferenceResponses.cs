namespace NursingMarketplace.Business.Dtos.Reference;

/// <summary>
/// Active governorate option for public reference lists.
/// </summary>
public sealed class GovernorateResponse
{
    /// <summary>
    /// Governorate identifier.
    /// </summary>
    /// <example>6</example>
    public int Id { get; init; }

    /// <summary>
    /// Arabic display name.
    /// </summary>
    /// <example>القاهرة</example>
    public string NameAr { get; init; } = string.Empty;

    /// <summary>
    /// English display name.
    /// </summary>
    /// <example>Cairo</example>
    public string NameEn { get; init; } = string.Empty;
}

/// <summary>
/// Active city option belonging to a governorate.
/// </summary>
public sealed class CityResponse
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
    /// <example>مدينة نصر</example>
    public string NameAr { get; init; } = string.Empty;

    /// <summary>
    /// English display name.
    /// </summary>
    /// <example>Nasr City</example>
    public string NameEn { get; init; } = string.Empty;
}

/// <summary>
/// Active nursing specialty option.
/// </summary>
public sealed class SpecialtyResponse
{
    /// <summary>
    /// Specialty identifier.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Arabic display name.
    /// </summary>
    /// <example>تمريض المسنين</example>
    public string NameAr { get; init; } = string.Empty;

    /// <summary>
    /// English display name.
    /// </summary>
    /// <example>Geriatric Nursing</example>
    public string NameEn { get; init; } = string.Empty;

    /// <summary>
    /// Optional description of the specialty.
    /// </summary>
    public string? Description { get; init; }
}

/// <summary>
/// Active service option with the specialties it belongs to.
/// </summary>
public sealed class ServiceResponse
{
    /// <summary>
    /// Service identifier.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Arabic display name.
    /// </summary>
    /// <example>رعاية المسنين</example>
    public string NameAr { get; init; } = string.Empty;

    /// <summary>
    /// English display name.
    /// </summary>
    /// <example>Elderly Care</example>
    public string NameEn { get; init; } = string.Empty;

    /// <summary>
    /// Identifiers of the active specialties this service belongs to.
    /// </summary>
    public IReadOnlyList<int> SpecialtyIds { get; init; } = [];
}
