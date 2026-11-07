namespace NursingMarketplace.Business.Services.Abstractions;

public interface IAuditService
{
    Task LogAsync(
        Guid? actorUserId,
        string action,
        string entityType,
        Guid? entityId,
        object? details = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
}
