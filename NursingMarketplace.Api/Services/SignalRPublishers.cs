using Microsoft.AspNetCore.SignalR;
using NursingMarketplace.Api.Hubs;
using NursingMarketplace.Business.Dtos.Chat;
using NursingMarketplace.Business.Dtos.Notification;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Services;

public sealed class SignalRChatPublisher(
    IHubContext<ChatHub> hubContext,
    ILogger<SignalRChatPublisher> logger) : IChatPublisher
{
    public async Task PublishMessageAsync(
        Guid bookingId,
        ChatMessageResponse message,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await hubContext.Clients
                .Group($"booking-{bookingId}")
                .SendAsync("ReceiveMessage", message, cancellationToken);
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException)
        {
            logger.LogError(
                exception,
                "Failed to publish chat message {MessageId}.",
                message.Id);
        }
    }

    public async Task PublishReadAsync(
        Guid bookingId,
        ChatReadResponse read,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await hubContext.Clients
                .Group($"booking-{bookingId}")
                .SendAsync("MessageRead", read, cancellationToken);
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException)
        {
            logger.LogError(
                exception,
                "Failed to publish chat read receipt for booking {BookingId}.",
                bookingId);
        }
    }
}

public sealed class SignalRNotificationPublisher(
    IHubContext<NotificationHub> hubContext,
    ILogger<SignalRNotificationPublisher> logger) : INotificationPublisher
{
    public async Task PublishAsync(
        Guid userId,
        NotificationResponse notification,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await hubContext.Clients
                .Group($"user-{userId}")
                .SendAsync("ReceiveNotification", notification, cancellationToken);
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException)
        {
            logger.LogError(
                exception,
                "Failed to publish notification {NotificationId}.",
                notification.Id);
        }
    }
}
