using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class NurseDocument
{
    public Guid Id { get; set; }

    public Guid NurseProfileId { get; set; }

    public NurseDocumentType Type { get; set; }

    public string? Title { get; set; }

    public Guid FileId { get; set; }

    public DateOnly? IssueDate { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public DateTime CreatedAt { get; set; }

    public NurseProfile NurseProfile { get; set; } = null!;

    public FileRecord File { get; set; } = null!;
}
