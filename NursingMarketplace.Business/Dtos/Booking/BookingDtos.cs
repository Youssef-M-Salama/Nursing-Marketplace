using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Dtos.Booking;

/// <summary>
/// Reason supplied when cancelling a booking.
/// </summary>
public sealed class CancelBookingRequest
{
    /// <summary>
    /// Cancellation reason (maximum 1000 characters). Required.
    /// </summary>
    /// <example>The patient was admitted to hospital.</example>
    public string? Reason { get; set; }
}

/// <summary>
/// Full booking details returned to a booking party or an administrator.
/// </summary>
public sealed class BookingResponse
{
    /// <summary>
    /// Booking identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Care request identifier the booking was created from.
    /// </summary>
    public Guid CareRequestId { get; init; }

    /// <summary>
    /// Accepted offer identifier.
    /// </summary>
    public Guid OfferId { get; init; }

    /// <summary>
    /// Client user identifier that owns the booking.
    /// </summary>
    public Guid ClientUserId { get; init; }

    /// <summary>
    /// Client full name.
    /// </summary>
    public string ClientFullName { get; init; } = string.Empty;

    /// <summary>
    /// Nurse profile identifier.
    /// </summary>
    public Guid NurseProfileId { get; init; }

    /// <summary>
    /// User identifier of the booked nurse.
    /// </summary>
    public Guid NurseUserId { get; init; }

    /// <summary>
    /// Booked nurse full name.
    /// </summary>
    public string NurseFullName { get; init; } = string.Empty;

    /// <summary>
    /// Patient profile identifier.
    /// </summary>
    public Guid PatientProfileId { get; init; }

    /// <summary>
    /// Patient full name, visible to booking parties after the booking exists.
    /// </summary>
    public string PatientFullName { get; init; } = string.Empty;

    /// <summary>
    /// Patient gender.
    /// </summary>
    public Gender PatientGender { get; init; }

    /// <summary>
    /// Optional patient date of birth.
    /// </summary>
    public DateOnly? PatientBirthDate { get; init; }

    /// <summary>
    /// Relationship of the patient to the booking client.
    /// </summary>
    public PatientRelation PatientRelation { get; init; }

    /// <summary>
    /// Type of care booked.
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
    /// Agreed price copied from the accepted offer.
    /// </summary>
    public decimal Price { get; init; }

    /// <summary>
    /// Pricing unit copied from the accepted offer.
    /// </summary>
    public PricingUnit PricingUnit { get; init; }

    /// <summary>
    /// UTC booking start time.
    /// </summary>
    public DateTime StartAt { get; init; }

    /// <summary>
    /// UTC booking end time.
    /// </summary>
    public DateTime EndAt { get; init; }

    /// <summary>
    /// Full service address copied from the care request.
    /// </summary>
    public string AddressLine { get; init; } = string.Empty;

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
    /// Current booking status.
    /// </summary>
    public BookingStatus Status { get; init; }

    /// <summary>
    /// UTC time the nurse marked the booking as started.
    /// </summary>
    public DateTime? StartedAt { get; init; }

    /// <summary>
    /// UTC time the client confirmed completion.
    /// </summary>
    public DateTime? ClientConfirmedAt { get; init; }

    /// <summary>
    /// UTC time the nurse confirmed completion.
    /// </summary>
    public DateTime? NurseConfirmedAt { get; init; }

    /// <summary>
    /// UTC time the booking was completed.
    /// </summary>
    public DateTime? CompletedAt { get; init; }

    /// <summary>
    /// User identifier of the cancelling party, when cancelled.
    /// </summary>
    public Guid? CancelledByUserId { get; init; }

    /// <summary>
    /// Cancellation reason, when cancelled.
    /// </summary>
    public string? CancelReason { get; init; }

    /// <summary>
    /// UTC time the booking was cancelled.
    /// </summary>
    public DateTime? CancelledAt { get; init; }

    /// <summary>
    /// Whether the booking was flagged after the nurse was suspended.
    /// </summary>
    public bool IsFlaggedForReview { get; init; }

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
/// Booking summary returned in the signed-in party's booking list.
/// </summary>
public sealed class BookingSummaryResponse
{
    /// <summary>
    /// Booking identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Care request identifier.
    /// </summary>
    public Guid CareRequestId { get; init; }

    /// <summary>
    /// Accepted offer identifier.
    /// </summary>
    public Guid OfferId { get; init; }

    /// <summary>
    /// Client user identifier.
    /// </summary>
    public Guid ClientUserId { get; init; }

    /// <summary>
    /// Nurse profile identifier.
    /// </summary>
    public Guid NurseProfileId { get; init; }

    /// <summary>
    /// Booked nurse full name.
    /// </summary>
    public string NurseFullName { get; init; } = string.Empty;

    /// <summary>
    /// Patient profile identifier.
    /// </summary>
    public Guid PatientProfileId { get; init; }

    /// <summary>
    /// Patient full name.
    /// </summary>
    public string PatientFullName { get; init; } = string.Empty;

    /// <summary>
    /// Type of care booked.
    /// </summary>
    public ServiceType ServiceType { get; init; }

    /// <summary>
    /// Agreed price copied from the accepted offer.
    /// </summary>
    public decimal Price { get; init; }

    /// <summary>
    /// Pricing unit copied from the accepted offer.
    /// </summary>
    public PricingUnit PricingUnit { get; init; }

    /// <summary>
    /// UTC booking start time.
    /// </summary>
    public DateTime StartAt { get; init; }

    /// <summary>
    /// UTC booking end time.
    /// </summary>
    public DateTime EndAt { get; init; }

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
    /// Current booking status.
    /// </summary>
    public BookingStatus Status { get; init; }

    /// <summary>
    /// Whether the booking is flagged for administrative review.
    /// </summary>
    public bool IsFlaggedForReview { get; init; }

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
/// Flagged booking entry returned to administrators.
/// </summary>
public sealed class FlaggedBookingResponse
{
    /// <summary>
    /// Booking identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Care request identifier.
    /// </summary>
    public Guid CareRequestId { get; init; }

    /// <summary>
    /// Accepted offer identifier.
    /// </summary>
    public Guid OfferId { get; init; }

    /// <summary>
    /// Client user identifier.
    /// </summary>
    public Guid ClientUserId { get; init; }

    /// <summary>
    /// Client full name.
    /// </summary>
    public string ClientFullName { get; init; } = string.Empty;

    /// <summary>
    /// Nurse profile identifier.
    /// </summary>
    public Guid NurseProfileId { get; init; }

    /// <summary>
    /// Booked nurse full name.
    /// </summary>
    public string NurseFullName { get; init; } = string.Empty;

    /// <summary>
    /// Patient profile identifier.
    /// </summary>
    public Guid PatientProfileId { get; init; }

    /// <summary>
    /// Patient full name.
    /// </summary>
    public string PatientFullName { get; init; } = string.Empty;

    /// <summary>
    /// Type of care booked.
    /// </summary>
    public ServiceType ServiceType { get; init; }

    /// <summary>
    /// Agreed price copied from the accepted offer.
    /// </summary>
    public decimal Price { get; init; }

    /// <summary>
    /// Pricing unit copied from the accepted offer.
    /// </summary>
    public PricingUnit PricingUnit { get; init; }

    /// <summary>
    /// UTC booking start time.
    /// </summary>
    public DateTime StartAt { get; init; }

    /// <summary>
    /// UTC booking end time.
    /// </summary>
    public DateTime EndAt { get; init; }

    /// <summary>
    /// Current booking status.
    /// </summary>
    public BookingStatus Status { get; init; }

    /// <summary>
    /// Whether the booking is flagged for administrative review.
    /// </summary>
    public bool IsFlaggedForReview { get; init; }

    /// <summary>
    /// Cancellation reason, when cancelled.
    /// </summary>
    public string? CancelReason { get; init; }

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// UTC last-update timestamp.
    /// </summary>
    public DateTime? UpdatedAt { get; init; }
}
