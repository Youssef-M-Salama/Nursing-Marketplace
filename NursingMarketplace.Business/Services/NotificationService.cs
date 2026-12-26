using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Notification;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class NotificationService(
    ApplicationDbContext db,
    IClock clock,
    INotificationPublisher publisher) : INotificationService
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public async Task SendAsync(
        Guid userId,
        string type,
        string title,
        string body,
        object? data = null,
        CancellationToken cancellationToken = default)
    {
        var template = NotificationTemplates.Resolve(type, title, body);
        var now = clock.UtcNow;

        var notification = new Notification
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Type = type,
            TitleAr = template.TitleAr,
            TitleEn = template.TitleEn,
            BodyAr = template.BodyAr,
            BodyEn = template.BodyEn,
            DataJson = data is null
                ? null
                : JsonSerializer.Serialize(data, data.GetType(), JsonOptions),
            IsRead = false,
            CreatedAt = now
        };

        db.Notifications.Add(notification);
        await db.SaveChangesAsync(cancellationToken);

        await publisher.PublishAsync(
            userId,
            ToResponse(notification),
            cancellationToken);
    }

    public Task OfferReceivedAsync(
        Guid clientUserId,
        Guid offerId,
        Guid careRequestId,
        CancellationToken cancellationToken = default)
        => SendAsync(
            clientUserId,
            NotificationTypes.OfferReceived,
            "New offer",
            "You have received a new offer on your care request.",
            new { OfferId = offerId, CareRequestId = careRequestId },
            cancellationToken);

    public async Task<PagedResponse<NotificationResponse>> GetMineAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(
            page,
            pageSize);

        var query = db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<NotificationResponse>
        {
            Items = items.Select(ToResponse).ToList(),
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            Total = total
        };
    }

    public async Task<UnreadCountResponse> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var count = await db.Notifications
            .AsNoTracking()
            .CountAsync(
                n => n.UserId == userId && !n.IsRead,
                cancellationToken);

        return new UnreadCountResponse { Count = count };
    }

    public async Task<MessageResponse> MarkReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        var notification = await db.Notifications
            .SingleOrDefaultAsync(
                n => n.Id == notificationId && n.UserId == userId,
                cancellationToken)
            ?? throw BusinessException.NotFound(
                "NOTIFICATION_NOT_FOUND",
                "The notification was not found.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await db.SaveChangesAsync(cancellationToken);
        }

        return new MessageResponse { Message = "Notification marked as read." };
    }

    public async Task<MessageResponse> MarkAllReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var unread = await db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);

        if (unread.Count > 0)
        {
            foreach (var notification in unread)
            {
                notification.IsRead = true;
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        return new MessageResponse { Message = "All notifications marked as read." };
    }

    private static NotificationResponse ToResponse(Notification notification)
        => new()
        {
            Id = notification.Id,
            Type = notification.Type,
            TitleAr = notification.TitleAr,
            TitleEn = notification.TitleEn,
            BodyAr = notification.BodyAr,
            BodyEn = notification.BodyEn,
            Data = DeserializeData(notification.DataJson),
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt
        };

    private static JsonElement? DeserializeData(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<JsonElement>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
