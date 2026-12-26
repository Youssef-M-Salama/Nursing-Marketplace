using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Services;

public sealed class UserPresenceTracker : IUserPresenceTracker
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, HashSet<string>> _connections = new();

    public void Connected(Guid userId, string connectionId)
    {
        lock (_gate)
        {
            if (!_connections.TryGetValue(userId, out var connections))
            {
                connections = new HashSet<string>(StringComparer.Ordinal);
                _connections[userId] = connections;
            }

            connections.Add(connectionId);
        }
    }

    public void Disconnected(Guid userId, string connectionId)
    {
        lock (_gate)
        {
            if (!_connections.TryGetValue(userId, out var connections))
            {
                return;
            }

            connections.Remove(connectionId);

            if (connections.Count == 0)
            {
                _connections.Remove(userId);
            }
        }
    }

    public bool IsOnline(Guid userId)
    {
        lock (_gate)
        {
            return _connections.TryGetValue(userId, out var connections)
                && connections.Count > 0;
        }
    }
}
