using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class NurseProfile
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public Gender Gender { get; set; }

    public DateOnly? BirthDate { get; set; }

    public Guid? ProfilePictureFileId { get; set; }

    public string? Education { get; set; }

    public int SpecialtyId { get; set; }

    public int ExperienceYears { get; set; }

    public string? Bio { get; set; }

    public int GovernorateId { get; set; }

    public NurseStatus Status { get; set; } = NurseStatus.Draft;

    public string? RejectionReason { get; set; }

    public string? SuspensionReason { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public decimal AverageRating { get; set; }

    public int RatingCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public Specialty Specialty { get; set; } = null!;

    public Governorate Governorate { get; set; } = null!;

    public FileRecord? ProfilePictureFile { get; set; }

    public ApplicationUser? ReviewedByUser { get; set; }

    public ICollection<NurseDocument> Documents { get; set; }
        = new List<NurseDocument>();

    public ICollection<NurseService> Services { get; set; }
        = new List<NurseService>();

    public ICollection<NurseServiceArea> ServiceAreas { get; set; }
        = new List<NurseServiceArea>();

    public ICollection<NurseRate> Rates { get; set; }
        = new List<NurseRate>();

    public ICollection<NurseAvailability> Availability { get; set; }
        = new List<NurseAvailability>();

    public ICollection<NurseSubscription> Subscriptions { get; set; }
        = new List<NurseSubscription>();

    public ICollection<OfferUsage> OfferUsages { get; set; }
        = new List<OfferUsage>();

    public ICollection<Offer> Offers { get; set; }
        = new List<Offer>();
}
