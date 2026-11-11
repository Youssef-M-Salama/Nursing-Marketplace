using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Dtos.Nurse;

/// <summary>
/// Editable nurse profile fields used when creating or updating a profile.
/// </summary>
public sealed class NurseProfileRequest
{
    /// <summary>
    /// Nurse gender. Required.
    /// </summary>
    /// <example>Female</example>
    public Gender? Gender { get; set; }

    /// <summary>
    /// Date of birth. Optional.
    /// </summary>
    /// <example>1992-04-18</example>
    public DateOnly? BirthDate { get; set; }

    /// <summary>
    /// Identifier of a previously uploaded profile-picture file. Optional.
    /// </summary>
    public Guid? ProfilePictureFileId { get; set; }

    /// <summary>
    /// Nursing education summary (maximum 500 characters). Optional.
    /// </summary>
    /// <example>Bachelor of Nursing, Cairo University</example>
    public string? Education { get; set; }

    /// <summary>
    /// Specialty identifier. Required and must be active.
    /// </summary>
    /// <example>1</example>
    public int SpecialtyId { get; set; }

    /// <summary>
    /// Years of nursing experience. Must be zero or greater.
    /// </summary>
    /// <example>6</example>
    public int ExperienceYears { get; set; }

    /// <summary>
    /// Short professional biography (maximum 2000 characters). Optional.
    /// </summary>
    public string? Bio { get; set; }

    /// <summary>
    /// Governorate identifier. Required and must be active.
    /// </summary>
    /// <example>1</example>
    public int GovernorateId { get; set; }
}

/// <summary>
/// Replaces the nurse's offered services.
/// </summary>
public sealed class NurseServicesRequest
{
    /// <summary>
    /// Active service identifiers the nurse offers.
    /// </summary>
    /// <example>[1, 3]</example>
    public IReadOnlyList<int> ServiceIds { get; set; } = [];
}

/// <summary>
/// Replaces the nurse's service areas.
/// </summary>
public sealed class NurseAreasRequest
{
    /// <summary>
    /// Active city identifiers the nurse covers.
    /// </summary>
    /// <example>[10, 11]</example>
    public IReadOnlyList<int> CityIds { get; set; } = [];
}

/// <summary>
/// Replaces the nurse's rate cards.
/// </summary>
public sealed class NurseRatesRequest
{
    /// <summary>
    /// Rate rows. Each (service type, pricing unit) pair must be unique.
    /// </summary>
    public IReadOnlyList<NurseRateItem> Rates { get; set; } = [];
}

/// <summary>
/// A single nurse rate row.
/// </summary>
public sealed class NurseRateItem
{
    /// <summary>
    /// Service type. Allowed values: <c>HourlyVisit</c>, <c>LongShift</c>, <c>LiveIn</c>.
    /// </summary>
    /// <example>HourlyVisit</example>
    public ServiceType ServiceType { get; set; }

    /// <summary>
    /// Pricing unit. Allowed values: <c>Hour</c>, <c>Visit</c>, <c>Shift</c>, <c>Day</c>, <c>Month</c>.
    /// </summary>
    /// <example>Hour</example>
    public PricingUnit PricingUnit { get; set; }

    /// <summary>
    /// Price in EGP. Must be zero or greater.
    /// </summary>
    /// <example>150.00</example>
    public decimal Price { get; set; }
}

/// <summary>
/// Replaces the nurse's weekly availability.
/// </summary>
public sealed class NurseAvailabilityRequest
{
    /// <summary>
    /// Availability slots.
    /// </summary>
    public IReadOnlyList<NurseAvailabilityItem> Slots { get; set; } = [];
}

/// <summary>
/// A single weekly availability slot.
/// </summary>
public sealed class NurseAvailabilityItem
{
    /// <summary>
    /// Day of week where 0 is Sunday and 6 is Saturday.
    /// </summary>
    /// <example>1</example>
    public int DayOfWeek { get; set; }

    /// <summary>
    /// Slot start time.
    /// </summary>
    /// <example>09:00:00</example>
    public TimeOnly StartTime { get; set; }

    /// <summary>
    /// Slot end time. Must be later than the start time.
    /// </summary>
    /// <example>17:00:00</example>
    public TimeOnly EndTime { get; set; }
}

/// <summary>
/// Full nurse profile returned to its owner.
/// </summary>
public sealed class NurseProfileResponse
{
    /// <summary>
    /// Nurse profile identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Owning user identifier.
    /// </summary>
    public Guid UserId { get; init; }

    /// <summary>
    /// Full display name of the nurse.
    /// </summary>
    public string FullName { get; init; } = string.Empty;

    /// <summary>
    /// Nurse gender.
    /// </summary>
    public Gender Gender { get; init; }

    /// <summary>
    /// Date of birth.
    /// </summary>
    public DateOnly? BirthDate { get; init; }

    /// <summary>
    /// Profile-picture file identifier.
    /// </summary>
    public Guid? ProfilePictureFileId { get; init; }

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
    /// Years of nursing experience.
    /// </summary>
    public int ExperienceYears { get; init; }

    /// <summary>
    /// Professional biography.
    /// </summary>
    public string? Bio { get; init; }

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
    /// Current verification status.
    /// </summary>
    public NurseStatus Status { get; init; }

    /// <summary>
    /// Reason supplied when the profile was rejected.
    /// </summary>
    public string? RejectionReason { get; init; }

    /// <summary>
    /// Reason supplied when the profile was suspended.
    /// </summary>
    public string? SuspensionReason { get; init; }

    /// <summary>
    /// UTC timestamp of the latest submission for review.
    /// </summary>
    public DateTime? SubmittedAt { get; init; }

    /// <summary>
    /// Identifier of the admin who last reviewed the profile.
    /// </summary>
    public Guid? ReviewedByUserId { get; init; }

    /// <summary>
    /// UTC timestamp of the last review.
    /// </summary>
    public DateTime? ReviewedAt { get; init; }

    /// <summary>
    /// Average rating. Defaults to zero until reviews exist.
    /// </summary>
    public decimal AverageRating { get; init; }

    /// <summary>
    /// Number of ratings received.
    /// </summary>
    public int RatingCount { get; init; }

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// UTC last-update timestamp.
    /// </summary>
    public DateTime? UpdatedAt { get; init; }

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

/// <summary>
/// A service offered by a nurse.
/// </summary>
public sealed class NurseServiceItemResponse
{
    /// <summary>
    /// Service identifier.
    /// </summary>
    public int ServiceId { get; init; }

    /// <summary>
    /// Service Arabic name.
    /// </summary>
    public string NameAr { get; init; } = string.Empty;

    /// <summary>
    /// Service English name.
    /// </summary>
    public string NameEn { get; init; } = string.Empty;
}

/// <summary>
/// A city covered by a nurse.
/// </summary>
public sealed class NurseServiceAreaResponse
{
    /// <summary>
    /// City identifier.
    /// </summary>
    public int CityId { get; init; }

    /// <summary>
    /// Parent governorate identifier.
    /// </summary>
    public int GovernorateId { get; init; }

    /// <summary>
    /// City Arabic name.
    /// </summary>
    public string NameAr { get; init; } = string.Empty;

    /// <summary>
    /// City English name.
    /// </summary>
    public string NameEn { get; init; } = string.Empty;
}

/// <summary>
/// A nurse rate card row.
/// </summary>
public sealed class NurseRateResponse
{
    /// <summary>
    /// Service type.
    /// </summary>
    public ServiceType ServiceType { get; init; }

    /// <summary>
    /// Pricing unit.
    /// </summary>
    public PricingUnit PricingUnit { get; init; }

    /// <summary>
    /// Price in EGP.
    /// </summary>
    public decimal Price { get; init; }
}

/// <summary>
/// A nurse weekly availability slot.
/// </summary>
public sealed class NurseAvailabilityResponse
{
    /// <summary>
    /// Day of week where 0 is Sunday and 6 is Saturday.
    /// </summary>
    public int DayOfWeek { get; init; }

    /// <summary>
    /// Slot start time.
    /// </summary>
    public TimeOnly StartTime { get; init; }

    /// <summary>
    /// Slot end time.
    /// </summary>
    public TimeOnly EndTime { get; init; }
}
