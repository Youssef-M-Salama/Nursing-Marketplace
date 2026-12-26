using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using NursingMarketplace.Business.Dtos.Chat;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Hubs;

[Authorize]
public sealed class ChatHub(
    IChatService chatService,
    IUserPresenceTracker presence) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User.RequireUserId();

        presence.Connected(userId, Context.ConnectionId);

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

    public async Task JoinBooking(Guid bookingId)
    {
        var userId = Context.User.RequireUserId();

        await chatService.EnsureCanAccessAsync(
            userId,
            bookingId,
            Context.ConnectionAborted);

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            $"booking-{bookingId}",
            Context.ConnectionAborted);
    }

    public Task<ChatMessageResponse> SendMessage(
        Guid bookingId,
        string? body,
        Guid? fileId)
    {
        var userId = Context.User.RequireUserId();

        return chatService.SendMessageAsync(
            userId,
            bookingId,
            new SendMessageRequest { Body = body, FileId = fileId },
            Context.ConnectionAborted);
    }

    public Task<ChatReadResponse> MarkRead(
        Guid bookingId,
        Guid? upToMessageId)
    {
        var userId = Context.User.RequireUserId();

        return chatService.MarkReadAsync(
            userId,
            bookingId,
            new MarkChatReadRequest { UpToMessageId = upToMessageId },
            Context.ConnectionAborted);
    }
}
