using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Chat;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

internal static class ChatTestHelpers
{
    public static async Task<ChatMessageResponse> SendAsync(
        TestHost host,
        Guid userId,
        Guid bookingId,
        string? body,
        Guid? fileId = null)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IChatService>();

        return await service.SendMessageAsync(
            userId,
            bookingId,
            new SendMessageRequest { Body = body, FileId = fileId });
    }

    public static async Task<PagedResponse<ChatMessageResponse>> GetMessagesAsync(
        TestHost host,
        Guid userId,
        Guid bookingId,
        Guid? before = null,
        int limit = Pagination.DefaultPageSize)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IChatService>();

        return await service.GetMessagesAsync(
            userId,
            bookingId,
            before,
            limit);
    }

    public static async Task<ChatReadResponse> MarkReadAsync(
        TestHost host,
        Guid userId,
        Guid bookingId,
        Guid? upToMessageId = null)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IChatService>();

        return await service.MarkReadAsync(
            userId,
            bookingId,
            new MarkChatReadRequest { UpToMessageId = upToMessageId });
    }

    public static async Task<ChatMessage> GetMessageAsync(
        TestHost host,
        Guid messageId)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.ChatMessages
            .AsNoTracking()
            .SingleAsync(m => m.Id == messageId);
    }

    public static async Task<List<Notification>> GetNotificationsAsync(
        TestHost host,
        Guid userId,
        string? type = null)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var query = db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        if (type is not null)
        {
            query = query.Where(n => n.Type == type);
        }

        return await query
            .OrderBy(n => n.CreatedAt)
            .ThenBy(n => n.Id)
            .ToListAsync();
    }
}
