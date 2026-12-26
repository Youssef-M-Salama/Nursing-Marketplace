using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Notification;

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

    Task OfferReceivedAsync(
        Guid clientUserId,
        Guid offerId,
        Guid careRequestId,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<NotificationResponse>> GetMineAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<UnreadCountResponse> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<MessageResponse> MarkReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default);

    Task<MessageResponse> MarkAllReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
