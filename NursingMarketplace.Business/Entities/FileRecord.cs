using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Entities;

public class FileRecord
{
    public Guid Id { get; set; }

    public Guid OwnerUserId { get; set; }

    public FilePurpose Purpose { get; set; }

    public string FileName { get; set; } = null!;

    public string ContentType { get; set; } = null!;

    public long SizeBytes { get; set; }

    public string StorageKey { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public ApplicationUser OwnerUser { get; set; } = null!;
}
