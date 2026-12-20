using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Dtos.Offer;

/// <summary>
/// Payload for submitting an offer on an eligible care request.
/// </summary>
public sealed class CreateOfferRequest
{
    /// <summary>
    /// Proposed price. Must be greater than zero.
    /// </summary>
    /// <example>450.00</example>
    public decimal Price { get; set; }

    /// <summary>
    /// Pricing unit. Required.
    /// Allowed values: <c>Hour</c>, <c>Visit</c>, <c>Shift</c>, <c>Day</c>, <c>Month</c>.
    /// </summary>
    /// <example>Visit</example>
    public PricingUnit? PricingUnit { get; set; }

    /// <summary>
    /// Optional availability note (maximum 500 characters).
    /// </summary>
    /// <example>Available from 8am to 2pm daily.</example>
    public string? AvailabilityNote { get; set; }

    /// <summary>
    /// Optional short introduction (maximum 1000 characters).
    /// </summary>
    /// <example>Home-care nurse with five years of experience.</example>
    public string? Intro { get; set; }

    /// <summary>
    /// Optional additional notes for the client (maximum 1000 characters).
    /// </summary>
    public string? Notes { get; set; }
}

/// <summary>
/// Payload for editing an active offer.
/// </summary>
public sealed class UpdateOfferRequest
{
    /// <summary>
    /// Proposed price. Must be greater than zero.
    /// </summary>
    /// <example>500.00</example>
    public decimal Price { get; set; }

    /// <summary>
    /// Pricing unit. Required.
    /// Allowed values: <c>Hour</c>, <c>Visit</c>, <c>Shift</c>, <c>Day</c>, <c>Month</c>.
    /// </summary>
    /// <example>Visit</example>
    public PricingUnit? PricingUnit { get; set; }

    /// <summary>
    /// Optional availability note (maximum 500 characters).
    /// </summary>
    /// <example>Available from 9am to 3pm daily.</example>
    public string? AvailabilityNote { get; set; }

    /// <summary>
    /// Optional short introduction (maximum 1000 characters).
    /// </summary>
    /// <example>Home-care nurse with five years of experience.</example>
    public string? Intro { get; set; }

    /// <summary>
    /// Optional additional notes for the client (maximum 1000 characters).
    /// </summary>
    /// <example>I can also assist with mobility exercises.</example>
    public string? Notes { get; set; }
}

/// <summary>
/// Offer details returned for the nurse who submitted it.
/// </summary>
public sealed class OfferResponse
{
    /// <summary>
    /// Offer identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Care request identifier.
    /// </summary>
    public Guid CareRequestId { get; init; }

    /// <summary>
    /// Nurse profile identifier.
    /// </summary>
    public Guid NurseProfileId { get; init; }

    /// <summary>
    /// Proposed price.
    /// </summary>
    public decimal Price { get; init; }

    /// <summary>
    /// Pricing unit.
    /// </summary>
    public PricingUnit PricingUnit { get; init; }

    /// <summary>
    /// Optional availability note.
    /// </summary>
    public string? AvailabilityNote { get; init; }

    /// <summary>
    /// Optional short introduction.
    /// </summary>
    public string? Intro { get; init; }

    /// <summary>
    /// Optional additional notes.
    /// </summary>
    public string? Notes { get; init; }

    /// <summary>
    /// Current offer status.
    /// </summary>
    public OfferStatus Status { get; init; }

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// UTC last-update timestamp.
    /// </summary>
    public DateTime? UpdatedAt { get; init; }
}

/// <summary>
/// Offer returned in the signed-in nurse's offer list, including a safe summary of the care request.
/// </summary>
public sealed class NurseOfferResponse
{
    /// <summary>
    /// Offer identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Care request identifier.
    /// </summary>
    public Guid CareRequestId { get; init; }

    /// <summary>
    /// Nurse profile identifier.
    /// </summary>
    public Guid NurseProfileId { get; init; }

    /// <summary>
    /// Proposed price.
    /// </summary>
    public decimal Price { get; init; }

    /// <summary>
    /// Pricing unit.
    /// </summary>
    public PricingUnit PricingUnit { get; init; }

    /// <summary>
    /// Optional availability note.
    /// </summary>
    public string? AvailabilityNote { get; init; }

    /// <summary>
    /// Optional short introduction.
    /// </summary>
    public string? Intro { get; init; }

    /// <summary>
    /// Optional additional notes.
    /// </summary>
    public string? Notes { get; init; }

    /// <summary>
    /// Current offer status.
    /// </summary>
    public OfferStatus Status { get; init; }

    /// <summary>
    /// Type of care requested.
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
    /// Current care request status.
    /// </summary>
    public RequestStatus CareRequestStatus { get; init; }

    /// <summary>
    /// UTC time after which the request is no longer open.
    /// </summary>
    public DateTime ExpiresAt { get; init; }

    /// <summary>
    /// UTC creation timestamp of the offer.
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// UTC last-update timestamp of the offer.
    /// </summary>
    public DateTime? UpdatedAt { get; init; }
}

/// <summary>
/// Offer returned to the owning client for comparing offers on one care request.
/// </summary>
public sealed class ClientOfferResponse
{
    /// <summary>
    /// Offer identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Care request identifier.
    /// </summary>
    public Guid CareRequestId { get; init; }

    /// <summary>
    /// Nurse profile identifier.
    /// </summary>
    public Guid NurseProfileId { get; init; }

    /// <summary>
    /// Nurse full name.
    /// </summary>
    public string NurseFullName { get; init; } = string.Empty;

    /// <summary>
    /// Proposed price.
    /// </summary>
    public decimal Price { get; init; }

    /// <summary>
    /// Pricing unit.
    /// </summary>
    public PricingUnit PricingUnit { get; init; }

    /// <summary>
    /// Optional availability note.
    /// </summary>
    public string? AvailabilityNote { get; init; }

    /// <summary>
    /// Optional short introduction.
    /// </summary>
    public string? Intro { get; init; }

    /// <summary>
    /// Optional additional notes.
    /// </summary>
    public string? Notes { get; init; }

    /// <summary>
    /// Current offer status.
    /// </summary>
    public OfferStatus Status { get; init; }

    /// <summary>
    /// Nurse average rating.
    /// </summary>
    public decimal NurseAverageRating { get; init; }

    /// <summary>
    /// Number of ratings the nurse has received.
    /// </summary>
    public int NurseRatingCount { get; init; }

    /// <summary>
    /// Nurse years of experience.
    /// </summary>
    public int NurseExperienceYears { get; init; }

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
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// UTC last-update timestamp.
    /// </summary>
    public DateTime? UpdatedAt { get; init; }
}
