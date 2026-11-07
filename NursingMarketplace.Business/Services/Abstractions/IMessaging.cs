namespace NursingMarketplace.Business.Services.Abstractions;

public interface ISmsSender
{
    Task SendAsync(
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task SendAsync(
        Guid userId,
        string type,
        string title,
        string body,
        object? data = null,
        CancellationToken cancellationToken = default);
}
