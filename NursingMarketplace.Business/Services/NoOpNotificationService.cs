using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class NoOpNotificationService : INotificationService
{
    public Task SendAsync(
        Guid userId,
        string type,
        string title,
        string body,
        object? data = null,
        CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
