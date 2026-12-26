using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class NotificationServiceTests
{
    [Fact]
    public async Task SendAsync_CreatesLocalizedRowAndPublishesEvent()
    {
        await using var host = await TestHost.CreateAsync();
        var userId = await host.RegisterClientAsync();
        var offerId = Guid.NewGuid();
        var requestId = Guid.NewGuid();

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<INotificationService>();

            await service.SendAsync(
                userId,
                NotificationTypes.OfferReceived,
                "New offer",
                "Fallback body",
                new { OfferId = offerId, CareRequestId = requestId });
        }

        var notification = Assert.Single(
            await ChatTestHelpers.GetNotificationsAsync(
                host,
                userId,
                NotificationTypes.OfferReceived));

        Assert.Equal("عرض جديد", notification.TitleAr);
        Assert.Equal("New offer", notification.TitleEn);
        Assert.False(string.IsNullOrWhiteSpace(notification.BodyAr));
        Assert.False(string.IsNullOrWhiteSpace(notification.BodyEn));
        Assert.NotEqual(notification.BodyAr, notification.BodyEn);
        Assert.False(notification.IsRead);
        Assert.Contains(offerId.ToString(), notification.DataJson);
        Assert.Contains(requestId.ToString(), notification.DataJson);

        var published = Assert.Single(host.NotificationPublisher.Published);
        Assert.Equal(userId, published.UserId);
        Assert.Equal(notification.Id, published.Notification.Id);
        Assert.Equal("عرض جديد", published.Notification.TitleAr);
        Assert.True(published.Notification.Data.HasValue);
        Assert.Equal(
            offerId,
            published.Notification.Data!.Value.GetProperty("offerId").GetGuid());
    }

    [Fact]
    public async Task GetMine_PaginatesNewestFirst()
    {
        await using var host = await TestHost.CreateAsync();
        var userId = await host.RegisterClientAsync();
        var otherId = await host.RegisterClientAsync("01000000993");

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<INotificationService>();

        await service.SendAsync(
            userId,
            NotificationTypes.BookingStarted,
            "Started",
            "Started");
        host.Clock.Advance(TimeSpan.FromMinutes(1));
        await service.SendAsync(
            userId,
            NotificationTypes.BookingCompleted,
            "Completed",
            "Completed");
        host.Clock.Advance(TimeSpan.FromMinutes(1));
        await service.SendAsync(
            userId,
            NotificationTypes.BookingCancelled,
            "Cancelled",
            "Cancelled");
        await service.SendAsync(
            otherId,
            NotificationTypes.BookingStarted,
            "Started",
            "Started");

        var firstPage = await service.GetMineAsync(userId, 1, 2);

        Assert.Equal(1, firstPage.Page);
        Assert.Equal(2, firstPage.PageSize);
        Assert.Equal(3, firstPage.Total);
        Assert.Equal(
            new[]
            {
                NotificationTypes.BookingCancelled,
                NotificationTypes.BookingCompleted
            },
            firstPage.Items.Select(item => item.Type).ToArray());
        Assert.Equal(
            "Booking cancelled",
            firstPage.Items[0].TitleEn);

        var secondPage = await service.GetMineAsync(userId, 2, 2);

        Assert.Equal(3, secondPage.Total);
        Assert.Equal(
            NotificationTypes.BookingStarted,
            Assert.Single(secondPage.Items).Type);
    }

    [Fact]
    public async Task UnreadCountAndReadOperations_AreUserScoped()
    {
        await using var host = await TestHost.CreateAsync();
        var userId = await host.RegisterClientAsync();
        var otherId = await host.RegisterClientAsync("01000000994");

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<INotificationService>();

            await service.SendAsync(
                userId,
                NotificationTypes.OfferReceived,
                "Offer",
                "Offer");
            await service.SendAsync(
                userId,
                NotificationTypes.BookingStarted,
                "Started",
                "Started");
            await service.SendAsync(
                otherId,
                NotificationTypes.BookingCompleted,
                "Completed",
                "Completed");
        }

        var rows = await ChatTestHelpers.GetNotificationsAsync(host, userId);
        var firstId = rows[0].Id;

        var otherRows = await ChatTestHelpers.GetNotificationsAsync(
            host,
            otherId);
        var otherNotificationId = otherRows[0].Id;

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<INotificationService>();

            Assert.Equal(2, (await service.GetUnreadCountAsync(userId)).Count);
            Assert.Equal(1, (await service.GetUnreadCountAsync(otherId)).Count);

            var marked = await service.MarkReadAsync(userId, firstId);
            Assert.Equal("Notification marked as read.", marked.Message);
            Assert.Equal(1, (await service.GetUnreadCountAsync(userId)).Count);

            var again = await service.MarkReadAsync(userId, firstId);
            Assert.Equal("Notification marked as read.", again.Message);
            Assert.Equal(1, (await service.GetUnreadCountAsync(userId)).Count);

            var notFound = await Assert.ThrowsAsync<BusinessException>(
                () => service.MarkReadAsync(userId, otherNotificationId));
            Assert.Equal("NOTIFICATION_NOT_FOUND", notFound.Code);
            Assert.Equal(404, notFound.StatusCode);

            var missing = await Assert.ThrowsAsync<BusinessException>(
                () => service.MarkReadAsync(userId, Guid.NewGuid()));
            Assert.Equal("NOTIFICATION_NOT_FOUND", missing.Code);

            var markedAll = await service.MarkAllReadAsync(userId);
            Assert.Equal(
                "All notifications marked as read.",
                markedAll.Message);
            Assert.Equal(0, (await service.GetUnreadCountAsync(userId)).Count);
            Assert.Equal(1, (await service.GetUnreadCountAsync(otherId)).Count);
        }
    }

    [Fact]
    public async Task NurseVerificationEvents_CreateNotificationRows()
    {
        await using var host = await TestHost.CreateAsync();
        var actorId = await host.RegisterClientAsync("01000000995");
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female);

        var approvalRows = await ChatTestHelpers.GetNotificationsAsync(
            host,
            nurse.UserId);
        Assert.Contains(
            approvalRows,
            row => row.Type == NotificationTypes.NurseReviewStarted);
        Assert.Contains(
            approvalRows,
            row => row.Type == NotificationTypes.NurseApproved);

        using (var scope = host.CreateScope())
        {
            var verification = scope.ServiceProvider
                .GetRequiredService<INurseVerificationService>();

            await verification.SuspendAsync(
                nurse.ProfileId,
                "Complaint under investigation.",
                actorId,
                null);
            await verification.UnsuspendAsync(
                nurse.ProfileId,
                actorId,
                null);
        }

        var rows = await ChatTestHelpers.GetNotificationsAsync(
            host,
            nurse.UserId);
        Assert.Contains(
            rows,
            row => row.Type == NotificationTypes.NurseSuspended
                && !string.IsNullOrWhiteSpace(row.TitleAr)
                && !string.IsNullOrWhiteSpace(row.BodyEn));
        Assert.Contains(
            rows,
            row => row.Type == NotificationTypes.NurseUnsuspended);

        var rejectedNurseId = await host.RegisterNurseAsync(
            phone: RequestTestHelpers.NextPhone());
        await NurseTestHelpers.CreateProfileAsync(host, rejectedNurseId);
        await NurseTestHelpers.AddLicenseAsync(host, rejectedNurseId);

        Guid rejectedProfileId;

        using (var scope = host.CreateScope())
        {
            var profiles = scope.ServiceProvider
                .GetRequiredService<INurseProfileService>();
            var verification = scope.ServiceProvider
                .GetRequiredService<INurseVerificationService>();

            var submitted = await profiles.SubmitAsync(rejectedNurseId);
            rejectedProfileId = submitted.Id;
            await verification.StartReviewAsync(
                rejectedProfileId,
                actorId,
                null);
            await verification.RejectAsync(
                rejectedProfileId,
                "Missing required documents.",
                actorId,
                null);
        }

        var rejectedRows = await ChatTestHelpers.GetNotificationsAsync(
            host,
            rejectedNurseId);
        Assert.Contains(
            rejectedRows,
            row => row.Type == NotificationTypes.NurseRejected
                && !string.IsNullOrWhiteSpace(row.TitleAr)
                && !string.IsNullOrWhiteSpace(row.BodyEn));
    }

    [Fact]
    public async Task OfferAndBookingEvents_CreateNotificationRows()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync("01000000996");
        var open = await OfferTestHelpers.CreateOpenRequestAsync(host, clientId);
        var firstNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            open.Seed);
        var secondNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            open.Seed);

        var firstOffer = await OfferTestHelpers.SubmitAsync(
            host,
            firstNurse.UserId,
            open.RequestId);
        await OfferTestHelpers.SubmitAsync(
            host,
            secondNurse.UserId,
            open.RequestId);

        var offerReceived = (await ChatTestHelpers.GetNotificationsAsync(
                host,
                clientId,
                NotificationTypes.OfferReceived))
            .ToList();
        Assert.Equal(2, offerReceived.Count);

        var booking = await BookingTestHelpers.AcceptAsync(
            host,
            clientId,
            firstOffer.Id);

        Assert.Single(await ChatTestHelpers.GetNotificationsAsync(
            host,
            firstNurse.UserId,
            NotificationTypes.OfferAccepted));
        Assert.Single(await ChatTestHelpers.GetNotificationsAsync(
            host,
            secondNurse.UserId,
            NotificationTypes.OfferClosed));

        await BookingTestHelpers.StartAsync(
            host,
            firstNurse.UserId,
            booking.Id);
        Assert.Single(await ChatTestHelpers.GetNotificationsAsync(
            host,
            clientId,
            NotificationTypes.BookingStarted));

        await BookingTestHelpers.ConfirmCompletionAsync(
            host,
            clientId,
            AppRoles.Client,
            booking.Id);
        Assert.Single(await ChatTestHelpers.GetNotificationsAsync(
            host,
            firstNurse.UserId,
            NotificationTypes.BookingCompleted));

        var cancelledBooking = await BookingTestHelpers.CreateBookingAsync(host);
        await BookingTestHelpers.CancelAsync(
            host,
            cancelledBooking.ClientId,
            AppRoles.Client,
            cancelledBooking.Booking.Id);

        Assert.Single(await ChatTestHelpers.GetNotificationsAsync(
            host,
            cancelledBooking.Nurse.UserId,
            NotificationTypes.BookingCancelled));

        var allRows = await ChatTestHelpers.GetNotificationsAsync(host, clientId);
        foreach (var row in allRows)
        {
            Assert.False(string.IsNullOrWhiteSpace(row.TitleAr));
            Assert.False(string.IsNullOrWhiteSpace(row.TitleEn));
            Assert.False(string.IsNullOrWhiteSpace(row.BodyAr));
            Assert.False(string.IsNullOrWhiteSpace(row.BodyEn));
        }
    }

    [Fact]
    public async Task NewRequestNotifier_NotifiesEligibleApprovedNursesOnce()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync("01000000997");
        var open = await OfferTestHelpers.CreateOpenRequestAsync(host, clientId);

        var eligibleNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            open.Seed);
        var ineligibleNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Male,
            open.Seed);

        using (var scope = host.CreateScope())
        {
            var notifier = scope.ServiceProvider
                .GetRequiredService<INewRequestNotifierService>();

            var created = await notifier.NotifyPendingAsync();
            Assert.Equal(1, created);

            var again = await notifier.NotifyPendingAsync();
            Assert.Equal(0, again);
        }

        var eligibleRows = await ChatTestHelpers.GetNotificationsAsync(
            host,
            eligibleNurse.UserId,
            NotificationTypes.NewRequest);
        var row = Assert.Single(eligibleRows);
        Assert.Contains(open.RequestId.ToString(), row.DataJson);

        var ineligibleRows = await ChatTestHelpers.GetNotificationsAsync(
            host,
            ineligibleNurse.UserId,
            NotificationTypes.NewRequest);
        Assert.Empty(ineligibleRows);
    }
}
