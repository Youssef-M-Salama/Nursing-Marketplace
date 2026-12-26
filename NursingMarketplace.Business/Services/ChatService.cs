using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Chat;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class ChatService(
    ApplicationDbContext db,
    IClock clock,
    ISettingsService settings,
    IChatPublisher chatPublisher,
    IUserPresenceTracker presence,
    INotificationService notificationService) : IChatService
{
    private const int DefaultReadOnlyAfterDays = 7;

    public async Task<PagedResponse<ChatMessageResponse>> GetMessagesAsync(
        Guid userId,
        Guid bookingId,
        Guid? beforeMessageId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var booking = await LoadBookingForPartyAsync(
            userId,
            bookingId,
            cancellationToken);

        var (page, pageSize) = Pagination.Normalize(1, limit);

        IQueryable<ChatMessage> query = db.ChatMessages
            .AsNoTracking()
            .Where(m => m.BookingId == booking.Id);

        if (beforeMessageId is { } cursorId)
        {
            var cursor = await db.ChatMessages
                .AsNoTracking()
                .Where(m => m.Id == cursorId && m.BookingId == booking.Id)
                .Select(m => (DateTime?)m.SentAt)
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw BusinessException.NotFound(
                    "MESSAGE_NOT_FOUND",
                    "The message was not found.");

            query = query.Where(m => m.SentAt < cursor);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await SelectMessages(
                query
                    .OrderByDescending(m => m.SentAt)
                    .ThenByDescending(m => m.Id)
                    .Take(pageSize))
            .ToListAsync(cancellationToken);

        return new PagedResponse<ChatMessageResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            Total = total
        };
    }

    public async Task<ChatMessageResponse> SendMessageAsync(
        Guid userId,
        Guid bookingId,
        SendMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var booking = await LoadBookingForPartyAsync(
            userId,
            bookingId,
            cancellationToken);

        await EnsureChatIsWritableAsync(booking, cancellationToken);

        var errors = new ValidationCollector();

        var body = string.IsNullOrWhiteSpace(request.Body)
            ? null
            : request.Body.Trim();

        if (body is not null && body.Length > 2000)
        {
            errors.Add(
                "body",
                "The message body must not exceed 2000 characters.");
        }

        FileRecord? file = null;

        if (request.FileId is { } fileId)
        {
            file = await db.Files
                .AsNoTracking()
                .SingleOrDefaultAsync(f => f.Id == fileId, cancellationToken);

            if (file is null
                || file.OwnerUserId != userId
                || file.Purpose != FilePurpose.ChatAttachment)
            {
                errors.Add(
                    "fileId",
                    "The file was not found or is not a chat attachment.");
            }
        }
        if (body is null && request.FileId is null)
        {
            errors.Add(
                "body",
                "A message body or an attachment is required.");
        }

        errors.ThrowIfAny();

        var now = clock.UtcNow;

        var message = new ChatMessage
        {
            Id = Guid.CreateVersion7(),
            BookingId = booking.Id,
            SenderUserId = userId,
            Body = body,
            FileId = file?.Id,
            SentAt = now,
            ReadAt = null
        };

        db.ChatMessages.Add(message);
        await db.SaveChangesAsync(cancellationToken);

        var response = new ChatMessageResponse
        {
            Id = message.Id,
            BookingId = message.BookingId,
            SenderUserId = message.SenderUserId,
            SenderFullName = booking.FullNameFor(userId),
            Body = message.Body,
            FileId = message.FileId,
            FileName = file?.FileName,
            ContentType = file?.ContentType,
            SentAt = message.SentAt,
            ReadAt = message.ReadAt
        };

        await chatPublisher.PublishMessageAsync(
            booking.Id,
            response,
            cancellationToken);

        var otherPartyUserId = booking.ClientUserId == userId
            ? booking.NurseUserId
            : booking.ClientUserId;

        if (!presence.IsOnline(otherPartyUserId))
        {
            await notificationService.SendAsync(
                otherPartyUserId,
                NotificationTypes.NewChatMessage,
                "New message",
                "You have a new chat message.",
                new
                {
                    BookingId = booking.Id,
                    MessageId = message.Id
                },
                cancellationToken);
        }

        return response;
    }

    public async Task<ChatReadResponse> MarkReadAsync(
        Guid userId,
        Guid bookingId,
        MarkChatReadRequest request,
        CancellationToken cancellationToken = default)
    {
        var booking = await LoadBookingForPartyAsync(
            userId,
            bookingId,
            cancellationToken);

        DateTime? cursorSentAt = null;

        if (request.UpToMessageId is { } cursorId)
        {
            cursorSentAt = await db.ChatMessages
                .AsNoTracking()
                .Where(m => m.Id == cursorId && m.BookingId == booking.Id)
                .Select(m => (DateTime?)m.SentAt)
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw BusinessException.NotFound(
                    "MESSAGE_NOT_FOUND",
                    "The message was not found.");
        }

        var query = db.ChatMessages
            .Where(m => m.BookingId == booking.Id
                && m.SenderUserId != userId
                && m.ReadAt == null);

        if (cursorSentAt is { } sentAt)
        {
            query = query.Where(m => m.SentAt <= sentAt);
        }

        var unread = await query.ToListAsync(cancellationToken);
        var now = clock.UtcNow;

        foreach (var message in unread)
        {
            message.ReadAt = now;
        }

        if (unread.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        var response = new ChatReadResponse
        {
            BookingId = booking.Id,
            MessageIds = unread.Select(m => m.Id).ToList(),
            ReadAt = now,
            ReadByUserId = userId
        };

        if (unread.Count > 0)
        {
            await chatPublisher.PublishReadAsync(
                booking.Id,
                response,
                cancellationToken);
        }

        return response;
    }

    public async Task EnsureCanAccessAsync(
        Guid userId,
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        await LoadBookingForPartyAsync(userId, bookingId, cancellationToken);
    }

    private async Task<BookingAccess> LoadBookingForPartyAsync(
        Guid userId,
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await db.Bookings
            .AsNoTracking()
            .Where(b => b.Id == bookingId)
            .Select(b => new BookingAccess(
                b.Id,
                b.ClientUserId,
                b.NurseProfile.UserId,
                b.Status,
                b.CompletedAt,
                b.CancelledAt,
                b.ClientUser.FullName,
                b.NurseProfile.User.FullName))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw BusinessException.NotFound(
                "BOOKING_NOT_FOUND",
                "The booking was not found.");

        if (booking.ClientUserId != userId && booking.NurseUserId != userId)
        {
            throw BusinessException.Forbidden(
                "CHAT_FORBIDDEN",
                "Only the booking parties can access this chat.");
        }

        return booking;
    }

    private async Task EnsureChatIsWritableAsync(
        BookingAccess booking,
        CancellationToken cancellationToken)
    {
        var closedAt = booking.Status switch
        {
            BookingStatus.Completed => booking.CompletedAt,
            BookingStatus.Cancelled => booking.CancelledAt,
            _ => null
        };

        if (closedAt is not { } terminalAt)
        {
            return;
        }

        var days = await settings.GetIntAsync(
            PlatformSettingKeys.ChatReadOnlyAfterDays,
            DefaultReadOnlyAfterDays,
            cancellationToken);

        if (days < 0)
        {
            days = DefaultReadOnlyAfterDays;
        }

        if (clock.UtcNow > terminalAt.AddDays(days))
        {
            throw BusinessException.Conflict(
                "CHAT_READ_ONLY",
                "Chat is read-only after the booking is closed.");
        }
    }

    private static IQueryable<ChatMessageResponse> SelectMessages(
        IQueryable<ChatMessage> query)
        => query.Select(m => new ChatMessageResponse
        {
            Id = m.Id,
            BookingId = m.BookingId,
            SenderUserId = m.SenderUserId,
            SenderFullName = m.SenderUser.FullName,
            Body = m.Body,
            FileId = m.FileId,
            FileName = m.FileId == null ? null : m.File!.FileName,
            ContentType = m.FileId == null ? null : m.File!.ContentType,
            SentAt = m.SentAt,
            ReadAt = m.ReadAt
        });

    private sealed record BookingAccess(
        Guid Id,
        Guid ClientUserId,
        Guid NurseUserId,
        BookingStatus Status,
        DateTime? CompletedAt,
        DateTime? CancelledAt,
        string ClientFullName,
        string NurseFullName)
    {
        public string FullNameFor(Guid userId)
            => userId == ClientUserId ? ClientFullName : NurseFullName;
    }
}
