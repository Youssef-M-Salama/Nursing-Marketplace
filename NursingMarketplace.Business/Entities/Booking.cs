using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class Booking
{
    public Guid Id { get; set; }

    public Guid CareRequestId { get; set; }

    public Guid OfferId { get; set; }

    public Guid ClientUserId { get; set; }

    public Guid NurseProfileId { get; set; }

    public Guid PatientProfileId { get; set; }

    public ServiceType ServiceType { get; set; }

    public decimal Price { get; set; }

    public PricingUnit PricingUnit { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public string AddressLine { get; set; } = null!;

    public int CityId { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    public DateTime? StartedAt { get; set; }

    public DateTime? ClientConfirmedAt { get; set; }

    public DateTime? NurseConfirmedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public Guid? CancelledByUserId { get; set; }

    public string? CancelReason { get; set; }

    public DateTime? CancelledAt { get; set; }

    public bool IsFlaggedForReview { get; set; }

    public uint RowVersion { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public CareRequest CareRequest { get; set; } = null!;

    public Offer Offer { get; set; } = null!;

    public ApplicationUser ClientUser { get; set; } = null!;

    public NurseProfile NurseProfile { get; set; } = null!;

    public PatientProfile PatientProfile { get; set; } = null!;

    public City City { get; set; } = null!;

    public ApplicationUser? CancelledByUser { get; set; }
}
