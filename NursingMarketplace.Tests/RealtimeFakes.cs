using NursingMarketplace.Business.Dtos.Chat;
using NursingMarketplace.Business.Dtos.Notification;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

internal sealed class FakeChatPublisher : IChatPublisher
{
    public List<(Guid BookingId, ChatMessageResponse Message)> Messages { get; } = [];

    public List<(Guid BookingId, ChatReadResponse Read)> Reads { get; } = [];

    public Task PublishMessageAsync(
        Guid bookingId,
        ChatMessageResponse message,
        CancellationToken cancellationToken = default)
    {
        Messages.Add((bookingId, message));
        return Task.CompletedTask;
    }

    public Task PublishReadAsync(
        Guid bookingId,
        ChatReadResponse read,
        CancellationToken cancellationToken = default)
    {
        Reads.Add((bookingId, read));
        return Task.CompletedTask;
    }
}

internal sealed class FakeNotificationPublisher : INotificationPublisher
{
    public List<(Guid UserId, NotificationResponse Notification)> Published { get; } = [];

    public Task PublishAsync(
        Guid userId,
        NotificationResponse notification,
        CancellationToken cancellationToken = default)
    {
        Published.Add((userId, notification));
        return Task.CompletedTask;
    }
}

internal sealed class FakeUserPresenceTracker : IUserPresenceTracker
{
    private readonly Dictionary<Guid, HashSet<string>> _connections = new();

    public void Connected(Guid userId, string connectionId)
    {
        if (!_connections.TryGetValue(userId, out var connections))
        {
            connections = new HashSet<string>(StringComparer.Ordinal);
            _connections[userId] = connections;
        }

        connections.Add(connectionId);
    }

    public void Disconnected(Guid userId, string connectionId)
    {
        if (_connections.TryGetValue(userId, out var connections))
        {
            connections.Remove(connectionId);

            if (connections.Count == 0)
            {
                _connections.Remove(userId);
            }
        }
    }

    public bool IsOnline(Guid userId)
        => _connections.TryGetValue(userId, out var connections)
            && connections.Count > 0;
}
