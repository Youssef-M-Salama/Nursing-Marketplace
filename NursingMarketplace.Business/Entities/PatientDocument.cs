namespace NursingMarketplace.Business.Entities;

public class PatientDocument
{
    public Guid Id { get; set; }

    public Guid PatientProfileId { get; set; }

    public Guid FileId { get; set; }

    public string? Title { get; set; }

    public DateTime CreatedAt { get; set; }

    public PatientProfile PatientProfile { get; set; } = null!;

    public FileRecord File { get; set; } = null!;
}
