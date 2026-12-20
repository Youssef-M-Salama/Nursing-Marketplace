using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class CareRequest
{
    public Guid Id { get; set; }

    public Guid ClientUserId { get; set; }

    public Guid PatientProfileId { get; set; }

    public Gender PatientGender { get; set; }

    public ServiceType ServiceType { get; set; }

    public int SpecialtyId { get; set; }

    public int? ServiceId { get; set; }

    public string? RequiredQualifications { get; set; }

    public int GovernorateId { get; set; }

    public int CityId { get; set; }

    public string AddressLine { get; set; } = null!;

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public string? ScheduleNotes { get; set; }

    public decimal? Budget { get; set; }

    public string? Instructions { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Open;

    public DateTime ExpiresAt { get; set; }

    public uint RowVersion { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public ApplicationUser ClientUser { get; set; } = null!;

    public PatientProfile PatientProfile { get; set; } = null!;

    public Specialty Specialty { get; set; } = null!;

    public Service? Service { get; set; }

    public Governorate Governorate { get; set; } = null!;

    public City City { get; set; } = null!;

    public ICollection<RequestDocument> Documents { get; set; }
        = new List<RequestDocument>();

    public ICollection<Offer> Offers { get; set; }
        = new List<Offer>();
}
