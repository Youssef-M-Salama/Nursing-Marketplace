namespace NursingMarketplace.Business.Entities;

public class RequestDocument
{
    public Guid RequestId { get; set; }

    public Guid FileId { get; set; }

    public DateTime CreatedAt { get; set; }

    public CareRequest Request { get; set; } = null!;

    public FileRecord File { get; set; } = null!;
}
