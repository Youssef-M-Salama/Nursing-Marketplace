namespace NursingMarketplace.Business.Entities;

public class AuditLog
{
    public AuditLog()
    {
        Id = Guid.CreateVersion7();
    }

    public Guid Id { get; set; }

    public Guid? ActorUserId { get; set; }

    public string Action { get; set; } = null!;

    public string EntityType { get; set; } = null!;

    public Guid? EntityId { get; set; }

    public string? Details { get; set; }

    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; }

    public ApplicationUser? ActorUser { get; set; }
}
