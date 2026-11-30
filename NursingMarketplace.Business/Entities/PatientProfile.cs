using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class PatientProfile
{
    public Guid Id { get; set; }

    public Guid ClientUserId { get; set; }

    public string FullName { get; set; } = null!;

    public Gender Gender { get; set; }

    public DateOnly? BirthDate { get; set; }

    public PatientRelation Relation { get; set; }

    public string? CareNotes { get; set; }

    public bool ConsentGiven { get; set; }

    public DateTime ConsentAt { get; set; }

    public bool IsArchived { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public ApplicationUser ClientUser { get; set; } = null!;

    public ICollection<PatientDocument> Documents { get; set; }
        = new List<PatientDocument>();
}
