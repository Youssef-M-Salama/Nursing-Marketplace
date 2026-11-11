using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Nurse;
using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Dtos.Admin;

/// <summary>
/// Filters and paging for the admin nurse review queue.
/// </summary>
public sealed class AdminNurseQuery
{
    /// <summary>
    /// Optional profile status filter. Allowed values: <c>Draft</c>, <c>Pending</c>, <c>UnderReview</c>, <c>Approved</c>, <c>Rejected</c>, <c>Suspended</c>.
    /// </summary>
    /// <example>Pending</example>
    public NurseStatus? Status { get; set; }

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
/// Admin nurse review-queue row.
/// </summary>
public sealed class AdminNurseListItemResponse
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
    /// Nurse full name.
    /// </summary>
    public string FullName { get; init; } = string.Empty;

    /// <summary>
    /// Nurse phone number.
    /// </summary>
    public string? PhoneNumber { get; init; }

    /// <summary>
    /// Nurse email address.
    /// </summary>
    public string? Email { get; init; }

    /// <summary>
    /// Nurse gender.
    /// </summary>
    public Gender Gender { get; init; }

    /// <summary>
    /// Specialty identifier.
    /// </summary>
    public int SpecialtyId { get; init; }

    /// <summary>
    /// Specialty English name.
    /// </summary>
    public string SpecialtyNameEn { get; init; } = string.Empty;

    /// <summary>
    /// Governorate identifier.
    /// </summary>
    public int GovernorateId { get; init; }

    /// <summary>
    /// Governorate English name.
    /// </summary>
    public string GovernorateNameEn { get; init; } = string.Empty;

    /// <summary>
    /// Current verification status.
    /// </summary>
    public NurseStatus Status { get; init; }

    /// <summary>
    /// Years of nursing experience.
    /// </summary>
    public int ExperienceYears { get; init; }

    /// <summary>
    /// Average rating.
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
    /// UTC timestamp of the latest submission.
    /// </summary>
    public DateTime? SubmittedAt { get; init; }
}

/// <summary>
/// Full admin view of a nurse profile including documents.
/// </summary>
public sealed class AdminNurseDetailResponse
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
    /// Nurse full name.
    /// </summary>
    public string FullName { get; init; } = string.Empty;

    /// <summary>
    /// Nurse phone number.
    /// </summary>
    public string? PhoneNumber { get; init; }

    /// <summary>
    /// Nurse email address.
    /// </summary>
    public string? Email { get; init; }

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
    /// UTC timestamp of the latest submission.
    /// </summary>
    public DateTime? SubmittedAt { get; init; }

    /// <summary>
    /// Identifier of the reviewing admin.
    /// </summary>
    public Guid? ReviewedByUserId { get; init; }

    /// <summary>
    /// UTC timestamp of the last review.
    /// </summary>
    public DateTime? ReviewedAt { get; init; }

    /// <summary>
    /// Average rating.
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
    /// Uploaded documents.
    /// </summary>
    public IReadOnlyList<NurseDocumentResponse> Documents { get; init; } = [];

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
/// Rejects a nurse profile with a mandatory reason.
/// </summary>
public sealed class RejectNurseRequest
{
    /// <summary>
    /// Reason shown to the nurse (1 to 1000 characters).
    /// </summary>
    /// <example>The license document has expired.</example>
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// Suspends an approved nurse profile with a mandatory reason.
/// </summary>
public sealed class SuspendNurseRequest
{
    /// <summary>
    /// Reason shown to the nurse (1 to 1000 characters).
    /// </summary>
    /// <example>Repeated cancellations reported by clients.</example>
    public string Reason { get; set; } = string.Empty;
}
