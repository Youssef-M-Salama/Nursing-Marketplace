using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Dtos.Patient;

/// <summary>
/// Creates a patient profile managed by the signed-in client.
/// </summary>
public sealed class CreatePatientRequest
{
    /// <summary>
    /// Patient full name (maximum 150 characters).
    /// </summary>
    /// <example>Sara Ahmed</example>
    public string? FullName { get; set; }

    /// <summary>
    /// Patient gender. Required and used for nurse matching.
    /// </summary>
    /// <example>Female</example>
    public Gender? Gender { get; set; }

    /// <summary>
    /// Optional date of birth.
    /// </summary>
    /// <example>1958-02-14</example>
    public DateOnly? BirthDate { get; set; }

    /// <summary>
    /// Relationship of the patient to the account owner. Required.
    /// Allowed values: <c>Self</c>, <c>Parent</c>, <c>Spouse</c>, <c>Child</c>, <c>Relative</c>, <c>Other</c>.
    /// </summary>
    /// <example>Parent</example>
    public PatientRelation Relation { get; set; }

    /// <summary>
    /// Optional care notes (maximum 2000 characters). Stored encrypted at rest.
    /// </summary>
    /// <example>Needs assistance with mobility and medication reminders.</example>
    public string? CareNotes { get; set; }

    /// <summary>
    /// Patient consent to store their data. Must be <c>true</c>.
    /// </summary>
    /// <example>true</example>
    public bool ConsentGiven { get; set; }
}

/// <summary>
/// Updates an existing patient profile managed by the signed-in client.
/// </summary>
public sealed class UpdatePatientRequest
{
    /// <summary>
    /// Patient full name (maximum 150 characters).
    /// </summary>
    /// <example>Sara Ahmed</example>
    public string? FullName { get; set; }

    /// <summary>
    /// Patient gender. Cannot change while the patient has an open request or active booking.
    /// </summary>
    /// <example>Female</example>
    public Gender? Gender { get; set; }

    /// <summary>
    /// Optional date of birth.
    /// </summary>
    /// <example>1958-02-14</example>
    public DateOnly? BirthDate { get; set; }

    /// <summary>
    /// Relationship of the patient to the account owner. Required.
    /// </summary>
    /// <example>Parent</example>
    public PatientRelation Relation { get; set; }

    /// <summary>
    /// Optional care notes (maximum 2000 characters). Stored encrypted at rest.
    /// </summary>
    /// <example>Needs assistance with mobility and medication reminders.</example>
    public string? CareNotes { get; set; }
}

/// <summary>
/// Patient profile returned to its owning client.
/// </summary>
public sealed class PatientProfileResponse
{
    /// <summary>
    /// Patient profile identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Owning client user identifier.
    /// </summary>
    public Guid ClientUserId { get; init; }

    /// <summary>
    /// Patient full name.
    /// </summary>
    public string FullName { get; init; } = string.Empty;

    /// <summary>
    /// Patient gender.
    /// </summary>
    public Gender Gender { get; init; }

    /// <summary>
    /// Date of birth.
    /// </summary>
    public DateOnly? BirthDate { get; init; }

    /// <summary>
    /// Relationship of the patient to the account owner.
    /// </summary>
    public PatientRelation Relation { get; init; }

    /// <summary>
    /// Decrypted care notes.
    /// </summary>
    public string? CareNotes { get; init; }

    /// <summary>
    /// Whether patient consent was given.
    /// </summary>
    public bool ConsentGiven { get; init; }

    /// <summary>
    /// UTC timestamp of when consent was recorded.
    /// </summary>
    public DateTime ConsentAt { get; init; }

    /// <summary>
    /// Whether the patient profile is archived.
    /// </summary>
    public bool IsArchived { get; init; }

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// UTC last-update timestamp.
    /// </summary>
    public DateTime? UpdatedAt { get; init; }

    /// <summary>
    /// Medical documents attached to the patient.
    /// </summary>
    public IReadOnlyList<PatientDocumentResponse> Documents { get; init; } = [];
}

/// <summary>
/// Attaches an uploaded medical file to a patient profile.
/// </summary>
public sealed class PatientDocumentRequest
{
    /// <summary>
    /// Identifier of a previously uploaded medical document file.
    /// </summary>
    public Guid FileId { get; set; }

    /// <summary>
    /// Optional human-readable document title (maximum 200 characters).
    /// </summary>
    /// <example>Blood test results</example>
    public string? Title { get; set; }
}

/// <summary>
/// Patient document metadata. The file itself is downloaded through the files endpoint.
/// </summary>
public sealed class PatientDocumentResponse
{
    /// <summary>
    /// Patient document identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Owning patient profile identifier.
    /// </summary>
    public Guid PatientProfileId { get; init; }

    /// <summary>
    /// Identifier of the attached file.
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
    /// Document title.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }
}
