using NursingMarketplace.Business.Dtos.Chat;
using NursingMarketplace.Business.Dtos.Notification;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IChatPublisher
{
    Task PublishMessageAsync(
        Guid bookingId,
        ChatMessageResponse message,
        CancellationToken cancellationToken = default);

    Task PublishReadAsync(
        Guid bookingId,
        ChatReadResponse read,
        CancellationToken cancellationToken = default);
}

public interface INotificationPublisher
{
    Task PublishAsync(
        Guid userId,
        NotificationResponse notification,
        CancellationToken cancellationToken = default);
}

public interface IUserPresenceTracker
{
    void Connected(Guid userId, string connectionId);

    void Disconnected(Guid userId, string connectionId);

    bool IsOnline(Guid userId);
}
