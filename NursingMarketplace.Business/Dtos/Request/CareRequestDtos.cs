using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Dtos.Request;

/// <summary>
/// Publishes a care request for one of the signed-in client's patients.
/// </summary>
public sealed class CreateCareRequestRequest
{
    /// <summary>
    /// Identifier of the client's patient profile the request is for.
    /// </summary>
    public Guid PatientProfileId { get; set; }

    /// <summary>
    /// Type of care required. Required.
    /// Allowed values: <c>HourlyVisit</c>, <c>LongShift</c>, <c>LiveIn</c>.
    /// </summary>
    /// <example>HourlyVisit</example>
    public ServiceType? ServiceType { get; set; }

    /// <summary>
    /// Nursing specialty identifier. Required and must be active.
    /// </summary>
    /// <example>1</example>
    public int SpecialtyId { get; set; }

    /// <summary>
    /// Optional service identifier. When set, it must be active and linked to the specialty.
    /// </summary>
    /// <example>2</example>
    public int? ServiceId { get; set; }

    /// <summary>
    /// Optional required qualifications for the nurse (maximum 1000 characters).
    /// </summary>
    public string? RequiredQualifications { get; set; }

    /// <summary>
    /// Governorate identifier. Required and must be active.
    /// </summary>
    /// <example>1</example>
    public int GovernorateId { get; set; }

    /// <summary>
    /// City identifier. Required, must be active, and must belong to the governorate.
    /// </summary>
    /// <example>1</example>
    public int CityId { get; set; }

    /// <summary>
    /// Street address for the visit (maximum 500 characters). Hidden from nurses before booking.
    /// </summary>
    /// <example>12 El Nasr Street, Apt 4</example>
    public string? AddressLine { get; set; }

    /// <summary>
    /// Optional latitude between -90 and 90.
    /// </summary>
    public decimal? Latitude { get; set; }

    /// <summary>
    /// Optional longitude between -180 and 180.
    /// </summary>
    public decimal? Longitude { get; set; }

    /// <summary>
    /// UTC start time of care. Must be far enough in the future to remain open until the expiry window.
    /// </summary>
    /// <example>2026-12-15T08:00:00Z</example>
    public DateTime StartAt { get; set; }

    /// <summary>
    /// UTC end time of care. Must be later than the start time.
    /// </summary>
    /// <example>2026-12-15T16:00:00Z</example>
    public DateTime EndAt { get; set; }

    /// <summary>
    /// Optional schedule notes, for example recurring shift times (maximum 1000 characters).
    /// </summary>
    /// <example>Every day 8pm-8am</example>
    public string? ScheduleNotes { get; set; }

    /// <summary>
    /// Optional budget offered for the request. Must not be negative.
    /// </summary>
    /// <example>750.00</example>
    public decimal? Budget { get; set; }

    /// <summary>
    /// Optional special instructions for the nurse (maximum 2000 characters).
    /// </summary>
    public string? Instructions { get; set; }
}

/// <summary>
/// Updates an open care request owned by the signed-in client.
/// </summary>
public sealed class UpdateCareRequestRequest
{
    /// <summary>
    /// Type of care required. Required.
    /// </summary>
    /// <example>HourlyVisit</example>
    public ServiceType? ServiceType { get; set; }

    /// <summary>
    /// Nursing specialty identifier. Required and must be active.
    /// </summary>
    /// <example>1</example>
    public int SpecialtyId { get; set; }

    /// <summary>
    /// Optional service identifier. When set, it must be active and linked to the specialty.
    /// </summary>
    /// <example>2</example>
    public int? ServiceId { get; set; }

    /// <summary>
    /// Optional required qualifications for the nurse (maximum 1000 characters).
    /// </summary>
    public string? RequiredQualifications { get; set; }

    /// <summary>
    /// Governorate identifier. Required and must be active.
    /// </summary>
    /// <example>1</example>
    public int GovernorateId { get; set; }

    /// <summary>
    /// City identifier. Required, must be active, and must belong to the governorate.
    /// </summary>
    /// <example>1</example>
    public int CityId { get; set; }

    /// <summary>
    /// Street address for the visit (maximum 500 characters). Hidden from nurses before booking.
    /// </summary>
    /// <example>12 El Nasr Street, Apt 4</example>
    public string? AddressLine { get; set; }

    /// <summary>
    /// Optional latitude between -90 and 90.
    /// </summary>
    public decimal? Latitude { get; set; }

    /// <summary>
    /// Optional longitude between -180 and 180.
    /// </summary>
    public decimal? Longitude { get; set; }

    /// <summary>
    /// UTC start time of care.
    /// </summary>
    /// <example>2026-12-15T08:00:00Z</example>
    public DateTime StartAt { get; set; }

    /// <summary>
    /// UTC end time of care. Must be later than the start time.
    /// </summary>
    /// <example>2026-12-15T16:00:00Z</example>
    public DateTime EndAt { get; set; }

    /// <summary>
    /// Optional schedule notes (maximum 1000 characters).
    /// </summary>
    public string? ScheduleNotes { get; set; }

    /// <summary>
    /// Optional budget offered for the request. Must not be negative.
    /// </summary>
    /// <example>750.00</example>
    public decimal? Budget { get; set; }

    /// <summary>
    /// Optional special instructions for the nurse (maximum 2000 characters).
    /// </summary>
    public string? Instructions { get; set; }
}

/// <summary>
/// Attaches a previously uploaded supporting file to a care request.
/// </summary>
public sealed class CareRequestDocumentRequest
{
    /// <summary>
    /// Identifier of a previously uploaded file with the request document purpose.
    /// </summary>
    public Guid FileId { get; set; }
}

/// <summary>
/// Metadata for a supporting document attached to a care request.
/// </summary>
public sealed class CareRequestDocumentResponse
{
    /// <summary>
    /// Care request identifier.
    /// </summary>
    public Guid RequestId { get; init; }

    /// <summary>
    /// Attached file identifier.
    /// </summary>
    public Guid FileId { get; init; }

    /// <summary>
    /// Original file name.
    /// </summary>
    public string FileName { get; init; } = string.Empty;

    /// <summary>
    /// File content type.
    /// </summary>
    public string ContentType { get; init; } = string.Empty;

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Compact care request returned in the client's request list.
/// </summary>
public sealed class CareRequestSummaryResponse
{
    /// <summary>
    /// Care request identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Patient profile identifier.
    /// </summary>
    public Guid PatientProfileId { get; init; }

    /// <summary>
    /// Patient full name.
    /// </summary>
    public string PatientFullName { get; init; } = string.Empty;

    /// <summary>
    /// Type of care required.
    /// </summary>
    public ServiceType ServiceType { get; init; }

    /// <summary>
    /// Nursing specialty identifier.
    /// </summary>
    public int SpecialtyId { get; init; }

    /// <summary>
    /// Specialty name in Arabic.
    /// </summary>
    public string SpecialtyNameAr { get; init; } = string.Empty;

    /// <summary>
    /// Specialty name in English.
    /// </summary>
    public string SpecialtyNameEn { get; init; } = string.Empty;

    /// <summary>
    /// City identifier.
    /// </summary>
    public int CityId { get; init; }

    /// <summary>
    /// City name in Arabic.
    /// </summary>
    public string CityNameAr { get; init; } = string.Empty;

    /// <summary>
    /// City name in English.
    /// </summary>
    public string CityNameEn { get; init; } = string.Empty;

    /// <summary>
    /// UTC start time of care.
    /// </summary>
    public DateTime StartAt { get; init; }

    /// <summary>
    /// UTC end time of care.
    /// </summary>
    public DateTime EndAt { get; init; }

    /// <summary>
    /// Optional budget offered for the request.
    /// </summary>
    public decimal? Budget { get; init; }

    /// <summary>
    /// Current request status.
    /// </summary>
    public RequestStatus Status { get; init; }

    /// <summary>
    /// UTC time after which the request is no longer open.
    /// </summary>
    public DateTime ExpiresAt { get; init; }

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Full care request returned to its owning client.
/// </summary>
public sealed class CareRequestResponse
{
    /// <summary>
    /// Care request identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Patient profile identifier.
    /// </summary>
    public Guid PatientProfileId { get; init; }

    /// <summary>
    /// Patient full name.
    /// </summary>
    public string PatientFullName { get; init; } = string.Empty;

    /// <summary>
    /// Patient gender copied when the request was created.
    /// </summary>
    public Gender PatientGender { get; init; }

    /// <summary>
    /// Type of care required.
    /// </summary>
    public ServiceType ServiceType { get; init; }

    /// <summary>
    /// Nursing specialty identifier.
    /// </summary>
    public int SpecialtyId { get; init; }

    /// <summary>
    /// Specialty name in Arabic.
    /// </summary>
    public string SpecialtyNameAr { get; init; } = string.Empty;

    /// <summary>
    /// Specialty name in English.
    /// </summary>
    public string SpecialtyNameEn { get; init; } = string.Empty;

    /// <summary>
    /// Optional service identifier.
    /// </summary>
    public int? ServiceId { get; init; }

    /// <summary>
    /// Optional service name in Arabic.
    /// </summary>
    public string? ServiceNameAr { get; init; }

    /// <summary>
    /// Optional service name in English.
    /// </summary>
    public string? ServiceNameEn { get; init; }

    /// <summary>
    /// Required nurse qualifications.
    /// </summary>
    public string? RequiredQualifications { get; init; }

    /// <summary>
    /// Governorate identifier.
    /// </summary>
    public int GovernorateId { get; init; }

    /// <summary>
    /// Governorate name in Arabic.
    /// </summary>
    public string GovernorateNameAr { get; init; } = string.Empty;

    /// <summary>
    /// Governorate name in English.
    /// </summary>
    public string GovernorateNameEn { get; init; } = string.Empty;

    /// <summary>
    /// City identifier.
    /// </summary>
    public int CityId { get; init; }

    /// <summary>
    /// City name in Arabic.
    /// </summary>
    public string CityNameAr { get; init; } = string.Empty;

    /// <summary>
    /// City name in English.
    /// </summary>
    public string CityNameEn { get; init; } = string.Empty;

    /// <summary>
    /// Street address for the visit.
    /// </summary>
    public string AddressLine { get; init; } = string.Empty;

    /// <summary>
    /// Optional latitude.
    /// </summary>
    public decimal? Latitude { get; init; }

    /// <summary>
    /// Optional longitude.
    /// </summary>
    public decimal? Longitude { get; init; }

    /// <summary>
    /// UTC start time of care.
    /// </summary>
    public DateTime StartAt { get; init; }

    /// <summary>
    /// UTC end time of care.
    /// </summary>
    public DateTime EndAt { get; init; }

    /// <summary>
    /// Optional schedule notes.
    /// </summary>
    public string? ScheduleNotes { get; init; }

    /// <summary>
    /// Optional budget offered for the request.
    /// </summary>
    public decimal? Budget { get; init; }

    /// <summary>
    /// Optional special instructions.
    /// </summary>
    public string? Instructions { get; init; }

    /// <summary>
    /// Current request status.
    /// </summary>
    public RequestStatus Status { get; init; }

    /// <summary>
    /// UTC time after which the request is no longer open.
    /// </summary>
    public DateTime ExpiresAt { get; init; }

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// UTC last-update timestamp.
    /// </summary>
    public DateTime? UpdatedAt { get; init; }

    /// <summary>
    /// Supporting documents attached to the request.
    /// </summary>
    public IReadOnlyList<CareRequestDocumentResponse> Documents { get; init; } = [];
}

/// <summary>
/// Compact care request returned to nurses during discovery. Never includes the street address or patient name.
/// </summary>
public sealed class NurseCareRequestSummaryResponse
{
    /// <summary>
    /// Care request identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Type of care required.
    /// </summary>
    public ServiceType ServiceType { get; init; }

    /// <summary>
    /// Nursing specialty identifier.
    /// </summary>
    public int SpecialtyId { get; init; }

    /// <summary>
    /// Specialty name in Arabic.
    /// </summary>
    public string SpecialtyNameAr { get; init; } = string.Empty;

    /// <summary>
    /// Specialty name in English.
    /// </summary>
    public string SpecialtyNameEn { get; init; } = string.Empty;

    /// <summary>
    /// Optional service identifier.
    /// </summary>
    public int? ServiceId { get; init; }

    /// <summary>
    /// Optional service name in Arabic.
    /// </summary>
    public string? ServiceNameAr { get; init; }

    /// <summary>
    /// Optional service name in English.
    /// </summary>
    public string? ServiceNameEn { get; init; }

    /// <summary>
    /// Required nurse qualifications.
    /// </summary>
    public string? RequiredQualifications { get; init; }

    /// <summary>
    /// Governorate identifier.
    /// </summary>
    public int GovernorateId { get; init; }

    /// <summary>
    /// Governorate name in Arabic.
    /// </summary>
    public string GovernorateNameAr { get; init; } = string.Empty;

    /// <summary>
    /// Governorate name in English.
    /// </summary>
    public string GovernorateNameEn { get; init; } = string.Empty;

    /// <summary>
    /// City identifier.
    /// </summary>
    public int CityId { get; init; }

    /// <summary>
    /// City name in Arabic.
    /// </summary>
    public string CityNameAr { get; init; } = string.Empty;

    /// <summary>
    /// City name in English.
    /// </summary>
    public string CityNameEn { get; init; } = string.Empty;

    /// <summary>
    /// UTC start time of care.
    /// </summary>
    public DateTime StartAt { get; init; }

    /// <summary>
    /// UTC end time of care.
    /// </summary>
    public DateTime EndAt { get; init; }

    /// <summary>
    /// Optional budget offered for the request.
    /// </summary>
    public decimal? Budget { get; init; }

    /// <summary>
    /// UTC time after which the request is no longer open.
    /// </summary>
    public DateTime ExpiresAt { get; init; }

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Care request detail returned to an eligible nurse. Never includes the street address or patient name.
/// </summary>
public sealed class NurseCareRequestDetailResponse
{
    /// <summary>
    /// Care request identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Patient gender. Used only for matching; the patient name is never exposed here.
    /// </summary>
    public Gender PatientGender { get; init; }

    /// <summary>
    /// Type of care required.
    /// </summary>
    public ServiceType ServiceType { get; init; }

    /// <summary>
    /// Nursing specialty identifier.
    /// </summary>
    public int SpecialtyId { get; init; }

    /// <summary>
    /// Specialty name in Arabic.
    /// </summary>
    public string SpecialtyNameAr { get; init; } = string.Empty;

    /// <summary>
    /// Specialty name in English.
    /// </summary>
    public string SpecialtyNameEn { get; init; } = string.Empty;

    /// <summary>
    /// Optional service identifier.
    /// </summary>
    public int? ServiceId { get; init; }

    /// <summary>
    /// Optional service name in Arabic.
    /// </summary>
    public string? ServiceNameAr { get; init; }

    /// <summary>
    /// Optional service name in English.
    /// </summary>
    public string? ServiceNameEn { get; init; }

    /// <summary>
    /// Required nurse qualifications.
    /// </summary>
    public string? RequiredQualifications { get; init; }

    /// <summary>
    /// Governorate identifier.
    /// </summary>
    public int GovernorateId { get; init; }

    /// <summary>
    /// Governorate name in Arabic.
    /// </summary>
    public string GovernorateNameAr { get; init; } = string.Empty;

    /// <summary>
    /// Governorate name in English.
    /// </summary>
    public string GovernorateNameEn { get; init; } = string.Empty;

    /// <summary>
    /// City identifier.
    /// </summary>
    public int CityId { get; init; }

    /// <summary>
    /// City name in Arabic.
    /// </summary>
    public string CityNameAr { get; init; } = string.Empty;

    /// <summary>
    /// City name in English.
    /// </summary>
    public string CityNameEn { get; init; } = string.Empty;

    /// <summary>
    /// UTC start time of care.
    /// </summary>
    public DateTime StartAt { get; init; }

    /// <summary>
    /// UTC end time of care.
    /// </summary>
    public DateTime EndAt { get; init; }

    /// <summary>
    /// Optional schedule notes.
    /// </summary>
    public string? ScheduleNotes { get; init; }

    /// <summary>
    /// Optional budget offered for the request.
    /// </summary>
    public decimal? Budget { get; init; }

    /// <summary>
    /// Optional special instructions.
    /// </summary>
    public string? Instructions { get; init; }

    /// <summary>
    /// UTC time after which the request is no longer open.
    /// </summary>
    public DateTime ExpiresAt { get; init; }

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// UTC last-update timestamp.
    /// </summary>
    public DateTime? UpdatedAt { get; init; }
}
