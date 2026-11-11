using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Dtos.Nurse;

/// <summary>
/// Attaches an uploaded file to the nurse profile as a document.
/// </summary>
public sealed class NurseDocumentRequest
{
    /// <summary>
    /// Identifier of the uploaded file.
    /// </summary>
    public Guid FileId { get; set; }

    /// <summary>
    /// Document type. Allowed values: <c>License</c>, <c>SyndicateCard</c>, <c>Certificate</c>, <c>Education</c>, <c>NationalId</c>, <c>Other</c>.
    /// </summary>
    /// <example>License</example>
    public NurseDocumentType Type { get; set; }

    /// <summary>
    /// Optional human-readable document title (maximum 200 characters).
    /// </summary>
    /// <example>Nursing license 2026</example>
    public string? Title { get; set; }

    /// <summary>
    /// Optional issue date.
    /// </summary>
    public DateOnly? IssueDate { get; set; }

    /// <summary>
    /// Optional expiry date.
    /// </summary>
    public DateOnly? ExpiryDate { get; set; }
}

/// <summary>
/// Nurse document metadata. The file itself is downloaded through the files endpoint.
/// </summary>
public sealed class NurseDocumentResponse
{
    /// <summary>
    /// Document identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Document type.
    /// </summary>
    public NurseDocumentType Type { get; init; }

    /// <summary>
    /// Document title.
    /// </summary>
    public string? Title { get; init; }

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
    /// Issue date.
    /// </summary>
    public DateOnly? IssueDate { get; init; }

    /// <summary>
    /// Expiry date.
    /// </summary>
    public DateOnly? ExpiryDate { get; init; }

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }
}
