using System.Text.Json;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class AuditService(ApplicationDbContext db) : IAuditService
{
    public async Task LogAsync(
        Guid? actorUserId,
        string action,
        string entityType,
        Guid? entityId,
        object? details = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var log = new AuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details is null ? null : JsonSerializer.Serialize(details),
            IpAddress = ipAddress
        };

        db.AuditLogs.Add(log);
        await db.SaveChangesAsync(cancellationToken);
    }
}
