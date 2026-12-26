using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Hubs;

[Authorize]
public sealed class NotificationHub(IUserPresenceTracker presence) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User.RequireUserId();

        presence.Connected(userId, Context.ConnectionId);

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            $"user-{userId}",
            Context.ConnectionAborted);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.User.TryGetUserId() is { } userId)
        {
            presence.Disconnected(userId, Context.ConnectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
