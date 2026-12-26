using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Booking;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class ChatServiceTests
{
    [Fact]
    public async Task SendMessage_StoresMessagePublishesEventAndNotifiesOfflineParty()
    {
        await using var host = await TestHost.CreateAsync();
        var booking = await BookingTestHelpers.CreateBookingAsync(host);

        var response = await ChatTestHelpers.SendAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            "  Hello nurse  ");

        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal(booking.Booking.Id, response.BookingId);
        Assert.Equal(booking.ClientId, response.SenderUserId);
        Assert.Equal("Test Actor", response.SenderFullName);
        Assert.Equal("Hello nurse", response.Body);
        Assert.Null(response.FileId);
        Assert.Null(response.ReadAt);
        Assert.Equal(host.Clock.UtcNow, response.SentAt);

        var row = await ChatTestHelpers.GetMessageAsync(host, response.Id);
        Assert.Equal("Hello nurse", row.Body);
        Assert.Null(row.ReadAt);

        var published = Assert.Single(host.ChatPublisher.Messages);
        Assert.Equal(booking.Booking.Id, published.BookingId);
        Assert.Equal(response.Id, published.Message.Id);

        var notifications = await ChatTestHelpers.GetNotificationsAsync(
            host,
            booking.Nurse.UserId,
            NotificationTypes.NewChatMessage);

        var notification = Assert.Single(notifications);
        Assert.False(string.IsNullOrWhiteSpace(notification.TitleAr));
        Assert.False(string.IsNullOrWhiteSpace(notification.TitleEn));
        Assert.False(string.IsNullOrWhiteSpace(notification.BodyAr));
        Assert.False(string.IsNullOrWhiteSpace(notification.BodyEn));
        Assert.Contains(booking.Booking.Id.ToString(), notification.DataJson);

        Assert.Contains(
            host.NotificationPublisher.Published,
            item => item.UserId == booking.Nurse.UserId
                && item.Notification.Type == NotificationTypes.NewChatMessage);
    }

    [Fact]
    public async Task SendMessage_WhenOtherPartyOnline_SkipsNotificationRow()
    {
        await using var host = await TestHost.CreateAsync();
        var booking = await BookingTestHelpers.CreateBookingAsync(host);

        host.Presence.Connected(booking.Nurse.UserId, "nurse-connection");

        await ChatTestHelpers.SendAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            "I am online.");

        var notifications = await ChatTestHelpers.GetNotificationsAsync(
            host,
            booking.Nurse.UserId,
            NotificationTypes.NewChatMessage);

        Assert.Empty(notifications);
    }

    [Fact]
    public async Task SendMessage_AttachmentOnly_IsDownloadableByOtherPartyOnly()
    {
        await using var host = await TestHost.CreateAsync();
        var booking = await BookingTestHelpers.CreateBookingAsync(host);
        var fileId = await NurseTestHelpers.UploadFileAsync(
            host,
            booking.ClientId,
            FilePurpose.ChatAttachment);

        var response = await ChatTestHelpers.SendAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            body: null,
            fileId: fileId);

        Assert.Null(response.Body);
        Assert.Equal(fileId, response.FileId);
        Assert.Equal("document.png", response.FileName);
        Assert.Equal("image/png", response.ContentType);

        using (var scope = host.CreateScope())
        {
            var fileService = scope.ServiceProvider
                .GetRequiredService<IFileService>();

            await using var download = await fileService.DownloadAsync(
                fileId,
                booking.Nurse.UserId,
                isAdmin: false);

            Assert.Equal("document.png", download.FileName);
            Assert.Equal("image/png", download.ContentType);
        }

        var outsiderId = await host.RegisterClientAsync("01000000991");

        using (var scope = host.CreateScope())
        {
            var fileService = scope.ServiceProvider
                .GetRequiredService<IFileService>();

            var exception = await Assert.ThrowsAsync<BusinessException>(
                () => fileService.DownloadAsync(
                    fileId,
                    outsiderId,
                    isAdmin: false));

            Assert.Equal("FILE_FORBIDDEN", exception.Code);
            Assert.Equal(403, exception.StatusCode);
        }
    }

    [Fact]
    public async Task SendMessage_AggregatesValidationErrors()
    {
        await using var host = await TestHost.CreateAsync();
        var booking = await BookingTestHelpers.CreateBookingAsync(host);
        var nurseFile = await NurseTestHelpers.UploadFileAsync(
            host,
            booking.Nurse.UserId,
            FilePurpose.ChatAttachment);
        var medicalFile = await NurseTestHelpers.UploadFileAsync(
            host,
            booking.ClientId,
            FilePurpose.MedicalDocument);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IChatService>();

        var tooLong = await Assert.ThrowsAsync<BusinessException>(
            () => service.SendMessageAsync(
                booking.ClientId,
                booking.Booking.Id,
                new Business.Dtos.Chat.SendMessageRequest
                {
                    Body = new string('a', 2001),
                    FileId = nurseFile
                }));

        Assert.Equal("VALIDATION_ERROR", tooLong.Code);
        Assert.Equal(400, tooLong.StatusCode);
        Assert.Contains("body", tooLong.Errors!.Keys);
        Assert.Contains("fileId", tooLong.Errors!.Keys);

        var empty = await Assert.ThrowsAsync<BusinessException>(
            () => service.SendMessageAsync(
                booking.ClientId,
                booking.Booking.Id,
                new Business.Dtos.Chat.SendMessageRequest()));

        Assert.Equal("VALIDATION_ERROR", empty.Code);
        Assert.Contains("body", empty.Errors!.Keys);

        var wrongPurpose = await Assert.ThrowsAsync<BusinessException>(
            () => service.SendMessageAsync(
                booking.ClientId,
                booking.Booking.Id,
                new Business.Dtos.Chat.SendMessageRequest
                {
                    Body = "With medical file.",
                    FileId = medicalFile
                }));

        Assert.Equal("VALIDATION_ERROR", wrongPurpose.Code);
        Assert.Contains("fileId", wrongPurpose.Errors!.Keys);

        var missingFile = await Assert.ThrowsAsync<BusinessException>(
            () => service.SendMessageAsync(
                booking.ClientId,
                booking.Booking.Id,
                new Business.Dtos.Chat.SendMessageRequest
                {
                    Body = "With missing file.",
                    FileId = Guid.NewGuid()
                }));

        Assert.Contains("fileId", missingFile.Errors!.Keys);
    }

    [Fact]
    public async Task Chat_RejectsOutsiderAndMissingBooking()
    {
        await using var host = await TestHost.CreateAsync();
        var booking = await BookingTestHelpers.CreateBookingAsync(host);
        var outsiderId = await host.RegisterClientAsync("01000000992");

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IChatService>();

        var sendException = await Assert.ThrowsAsync<BusinessException>(
            () => service.SendMessageAsync(
                outsiderId,
                booking.Booking.Id,
                new Business.Dtos.Chat.SendMessageRequest { Body = "Hi" }));

        Assert.Equal("CHAT_FORBIDDEN", sendException.Code);
        Assert.Equal(403, sendException.StatusCode);

        var listException = await Assert.ThrowsAsync<BusinessException>(
            () => service.GetMessagesAsync(
                outsiderId,
                booking.Booking.Id,
                null,
                20));

        Assert.Equal("CHAT_FORBIDDEN", listException.Code);
        Assert.Equal(403, listException.StatusCode);

        var readException = await Assert.ThrowsAsync<BusinessException>(
            () => service.MarkReadAsync(
                outsiderId,
                booking.Booking.Id,
                new Business.Dtos.Chat.MarkChatReadRequest()));

        Assert.Equal("CHAT_FORBIDDEN", readException.Code);

        var accessException = await Assert.ThrowsAsync<BusinessException>(
            () => service.EnsureCanAccessAsync(
                outsiderId,
                booking.Booking.Id));

        Assert.Equal("CHAT_FORBIDDEN", accessException.Code);

        var missingException = await Assert.ThrowsAsync<BusinessException>(
            () => service.GetMessagesAsync(
                booking.ClientId,
                Guid.NewGuid(),
                null,
                20));

        Assert.Equal("BOOKING_NOT_FOUND", missingException.Code);
        Assert.Equal(404, missingException.StatusCode);
    }

    [Fact]
    public async Task Exchange_PartiesCanSendAndReadMessages()
    {
        await using var host = await TestHost.CreateAsync();
        var booking = await BookingTestHelpers.CreateBookingAsync(host);

        var clientMessage = await ChatTestHelpers.SendAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            "Client message.");

        host.Clock.Advance(TimeSpan.FromMinutes(1));

        var nurseMessage = await ChatTestHelpers.SendAsync(
            host,
            booking.Nurse.UserId,
            booking.Booking.Id,
            "Nurse reply.");

        Assert.Equal(booking.Booking.Id, nurseMessage.BookingId);
        Assert.Equal(booking.Nurse.UserId, nurseMessage.SenderUserId);
        Assert.Equal("Test Nurse", nurseMessage.SenderFullName);
        Assert.Equal("Nurse reply.", nurseMessage.Body);

        var page = await ChatTestHelpers.GetMessagesAsync(
            host,
            booking.ClientId,
            booking.Booking.Id);

        Assert.Equal(2, page.Total);
        Assert.Equal(
            new[] { nurseMessage.Id, clientMessage.Id },
            page.Items.Select(item => item.Id).ToArray());
        Assert.Equal("Test Nurse", page.Items[0].SenderFullName);
        Assert.Equal("Test Actor", page.Items[1].SenderFullName);
    }

    [Fact]
    public async Task GetMessages_PaginatesNewestFirstWithBeforeCursor()
    {
        await using var host = await TestHost.CreateAsync();
        var booking = await BookingTestHelpers.CreateBookingAsync(host);

        var first = await ChatTestHelpers.SendAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            "One");
        host.Clock.Advance(TimeSpan.FromMinutes(1));
        var second = await ChatTestHelpers.SendAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            "Two");
        host.Clock.Advance(TimeSpan.FromMinutes(1));
        var third = await ChatTestHelpers.SendAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            "Three");

        var latest = await ChatTestHelpers.GetMessagesAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            limit: 2);

        Assert.Equal(2, latest.PageSize);
        Assert.Equal(3, latest.Total);
        Assert.Equal(
            new[] { third.Id, second.Id },
            latest.Items.Select(item => item.Id).ToArray());

        var older = await ChatTestHelpers.GetMessagesAsync(
            host,
            booking.Nurse.UserId,
            booking.Booking.Id,
            before: second.Id,
            limit: 2);

        Assert.Equal(1, older.Total);
        Assert.Equal(first.Id, Assert.Single(older.Items).Id);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IChatService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.GetMessagesAsync(
                booking.ClientId,
                booking.Booking.Id,
                Guid.NewGuid(),
                20));

        Assert.Equal("MESSAGE_NOT_FOUND", exception.Code);
        Assert.Equal(404, exception.StatusCode);
    }

    [Fact]
    public async Task MarkRead_UpdatesReadAtAndPublishesReadReceipt()
    {
        await using var host = await TestHost.CreateAsync();
        var booking = await BookingTestHelpers.CreateBookingAsync(host);

        var first = await ChatTestHelpers.SendAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            "First");
        host.Clock.Advance(TimeSpan.FromMinutes(1));
        var second = await ChatTestHelpers.SendAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            "Second");
        host.Clock.Advance(TimeSpan.FromMinutes(1));

        var read = await ChatTestHelpers.MarkReadAsync(
            host,
            booking.Nurse.UserId,
            booking.Booking.Id);

        Assert.Equal(booking.Booking.Id, read.BookingId);
        Assert.Equal(booking.Nurse.UserId, read.ReadByUserId);
        Assert.Equal(host.Clock.UtcNow, read.ReadAt);
        Assert.Equal(
            new[] { first.Id, second.Id },
            read.MessageIds.OrderBy(id => id).ToArray());

        var row = await ChatTestHelpers.GetMessageAsync(host, first.Id);
        Assert.Equal(host.Clock.UtcNow, row.ReadAt);

        var published = Assert.Single(host.ChatPublisher.Reads);
        Assert.Equal(booking.Booking.Id, published.BookingId);
        Assert.Equal(2, published.Read.MessageIds.Count);

        var secondRow = await ChatTestHelpers.GetMessageAsync(host, second.Id);
        Assert.Equal(host.Clock.UtcNow, secondRow.ReadAt);

        var again = await ChatTestHelpers.MarkReadAsync(
            host,
            booking.Nurse.UserId,
            booking.Booking.Id);

        Assert.Empty(again.MessageIds);
        Assert.Single(host.ChatPublisher.Reads);

        host.Clock.Advance(TimeSpan.FromMinutes(1));
        var nurseReply = await ChatTestHelpers.SendAsync(
            host,
            booking.Nurse.UserId,
            booking.Booking.Id,
            "Reply");
        var clientRead = await ChatTestHelpers.MarkReadAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            upToMessageId: nurseReply.Id);

        Assert.Equal(nurseReply.Id, Assert.Single(clientRead.MessageIds));
    }

    [Fact]
    public async Task MarkRead_WithCursor_MarksOnlyMessagesUpToCursor()
    {
        await using var host = await TestHost.CreateAsync();
        var booking = await BookingTestHelpers.CreateBookingAsync(host);

        var first = await ChatTestHelpers.SendAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            "First");
        host.Clock.Advance(TimeSpan.FromMinutes(1));
        var second = await ChatTestHelpers.SendAsync(
            host,
            booking.ClientId,
            booking.Booking.Id,
            "Second");

        var read = await ChatTestHelpers.MarkReadAsync(
            host,
            booking.Nurse.UserId,
            booking.Booking.Id,
            upToMessageId: first.Id);

        Assert.Equal(first.Id, Assert.Single(read.MessageIds));
        Assert.NotNull((await ChatTestHelpers.GetMessageAsync(host, first.Id)).ReadAt);
        Assert.Null((await ChatTestHelpers.GetMessageAsync(host, second.Id)).ReadAt);
    }

    [Fact]
    public async Task Chat_IsReadOnlyAfterConfiguredDaysFromCompletion()
    {
        await using var host = await TestHost.CreateAsync();
        var booking = await BookingTestHelpers.CreateBookingAsync(host);
        var bookingId = booking.Booking.Id;

        await BookingTestHelpers.StartAsync(
            host,
            booking.Nurse.UserId,
            bookingId);

        var completed = await BookingTestHelpers.ConfirmCompletionAsync(
            host,
            booking.ClientId,
            AppRoles.Client,
            bookingId);

        Assert.Equal(BookingStatus.Completed, completed.Status);

        host.Clock.Advance(TimeSpan.FromDays(7));

        var allowed = await ChatTestHelpers.SendAsync(
            host,
            booking.ClientId,
            bookingId,
            "Still writable at the boundary.");
        Assert.Equal(bookingId, allowed.BookingId);

        host.Clock.Advance(TimeSpan.FromSeconds(1));

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IChatService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.SendMessageAsync(
                booking.ClientId,
                bookingId,
                new Business.Dtos.Chat.SendMessageRequest
                {
                    Body = "Too late."
                }));

        Assert.Equal("CHAT_READ_ONLY", exception.Code);
        Assert.Equal(409, exception.StatusCode);

        var history = await ChatTestHelpers.GetMessagesAsync(
            host,
            booking.Nurse.UserId,
            bookingId);

        Assert.Single(history.Items);
    }

    [Fact]
    public async Task Chat_IsReadOnlyAfterConfiguredDaysFromCancellation()
    {
        await using var host = await TestHost.CreateAsync();
        var booking = await BookingTestHelpers.CreateBookingAsync(host);
        var bookingId = booking.Booking.Id;

        var cancelled = await BookingTestHelpers.CancelAsync(
            host,
            booking.ClientId,
            AppRoles.Client,
            bookingId);

        Assert.Equal(BookingStatus.Cancelled, cancelled.Status);

        host.Clock.Advance(TimeSpan.FromDays(7) + TimeSpan.FromSeconds(1));

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IChatService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.SendMessageAsync(
                booking.Nurse.UserId,
                bookingId,
                new Business.Dtos.Chat.SendMessageRequest
                {
                    Body = "Too late."
                }));

        Assert.Equal("CHAT_READ_ONLY", exception.Code);
        Assert.Equal(409, exception.StatusCode);
    }
}
