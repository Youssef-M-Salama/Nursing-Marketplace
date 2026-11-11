using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Dtos.Nurse;

/// <summary>
/// Public nurse profile. Contact details and documents are never included.
/// </summary>
public sealed class PublicNurseProfileResponse
{
    /// <summary>
    /// Nurse profile identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Full display name of the nurse.
    /// </summary>
    public string FullName { get; init; } = string.Empty;

    /// <summary>
    /// Nurse gender.
    /// </summary>
    public Gender Gender { get; init; }

    /// <summary>
    /// Nursing education summary.
    /// </summary>
    public string? Education { get; init; }

    /// <summary>
    /// Specialty identifier.
    /// </summary>
    public int SpecialtyId { get; init; }

    /// <summary>
    /// Specialty Arabic name.
    /// </summary>
    public string SpecialtyNameAr { get; init; } = string.Empty;

    /// <summary>
    /// Specialty English name.
    /// </summary>
    public string SpecialtyNameEn { get; init; } = string.Empty;

    /// <summary>
    /// Governorate identifier.
    /// </summary>
    public int GovernorateId { get; init; }

    /// <summary>
    /// Governorate Arabic name.
    /// </summary>
    public string GovernorateNameAr { get; init; } = string.Empty;

    /// <summary>
    /// Governorate English name.
    /// </summary>
    public string GovernorateNameEn { get; init; } = string.Empty;

    /// <summary>
    /// Years of nursing experience.
    /// </summary>
    public int ExperienceYears { get; init; }

    /// <summary>
    /// Professional biography.
    /// </summary>
    public string? Bio { get; init; }

    /// <summary>
    /// Average rating.
    /// </summary>
    public decimal AverageRating { get; init; }

    /// <summary>
    /// Number of ratings received.
    /// </summary>
    public int RatingCount { get; init; }

    /// <summary>
    /// Services offered by the nurse.
    /// </summary>
    public IReadOnlyList<NurseServiceItemResponse> Services { get; init; } = [];

    /// <summary>
    /// Cities covered by the nurse.
    /// </summary>
    public IReadOnlyList<NurseServiceAreaResponse> ServiceAreas { get; init; } = [];

    /// <summary>
    /// Rate cards configured by the nurse.
    /// </summary>
    public IReadOnlyList<NurseRateResponse> Rates { get; init; } = [];

    /// <summary>
    /// Weekly availability slots.
    /// </summary>
    public IReadOnlyList<NurseAvailabilityResponse> Availability { get; init; } = [];
}
