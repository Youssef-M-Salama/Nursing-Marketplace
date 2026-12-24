using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Booking;
using NursingMarketplace.Business.Dtos.Patient;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class BookingServiceTests
{
    [Fact]
    public async Task Accept_CreatesBookingUpdatesRequestAndClosesOtherOffers()
    {
        await using var host = await TestHost.CreateAsync();
        var open = await BookingTestHelpers.CreateOpenOfferAsync(host);

        var otherNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            open.Seed);
        var thirdNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            open.Seed);

        var otherOffer = await OfferTestHelpers.SubmitAsync(
            host,
            otherNurse.UserId,
            open.RequestId);
        var thirdOffer = await OfferTestHelpers.SubmitAsync(
            host,
            thirdNurse.UserId,
            open.RequestId);

        var booking = await BookingTestHelpers.AcceptAsync(
            host,
            open.ClientId,
            open.Offer.Id);

        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(open.RequestId, booking.CareRequestId);
        Assert.Equal(open.Offer.Id, booking.OfferId);
        Assert.Equal(open.ClientId, booking.ClientUserId);
        Assert.Equal(open.Nurse.ProfileId, booking.NurseProfileId);
        Assert.Equal(open.Nurse.UserId, booking.NurseUserId);
        Assert.Equal(open.PatientId, booking.PatientProfileId);
        Assert.Equal("Sara Ahmed", booking.PatientFullName);
        Assert.Equal(Gender.Female, booking.PatientGender);
        Assert.Equal("Test Actor", booking.ClientFullName);
        Assert.Equal("Test Nurse", booking.NurseFullName);
        Assert.Equal(ServiceType.HourlyVisit, booking.ServiceType);
        Assert.Equal(450m, booking.Price);
        Assert.Equal(PricingUnit.Visit, booking.PricingUnit);
        Assert.Equal("12 El Nasr Street, Apt 4", booking.AddressLine);
        Assert.Equal(open.Seed.CityId, booking.CityId);
        Assert.Equal(open.Seed.GovernorateId, booking.GovernorateId);
        Assert.False(string.IsNullOrWhiteSpace(booking.CityNameEn));
        Assert.False(string.IsNullOrWhiteSpace(booking.GovernorateNameEn));
        Assert.False(string.IsNullOrWhiteSpace(booking.SpecialtyNameEn));
        Assert.NotNull(booking.StartAt);
        Assert.True(booking.EndAt > booking.StartAt);
        Assert.Null(booking.StartedAt);
        Assert.Null(booking.CompletedAt);
        Assert.False(booking.IsFlaggedForReview);

        Assert.Equal(1u, await BookingTestHelpers.CountAsync(host));
        Assert.Equal(
            RequestStatus.Booked,
            await BookingTestHelpers.GetRequestStatusAsync(host, open.RequestId));
        Assert.Equal(
            OfferStatus.Accepted,
            await BookingTestHelpers.GetOfferStatusAsync(host, open.Offer.Id));
        Assert.Equal(
            OfferStatus.Closed,
            await BookingTestHelpers.GetOfferStatusAsync(host, otherOffer.Id));
        Assert.Equal(
            OfferStatus.Closed,
            await BookingTestHelpers.GetOfferStatusAsync(host, thirdOffer.Id));
    }

    [Fact]
    public async Task Accept_RevalidatesEligibilityAndFailsWhenNurseSuspended()
    {
        await using var host = await TestHost.CreateAsync();
        var open = await BookingTestHelpers.CreateOpenOfferAsync(host);

        using (var scope = host.CreateScope())
        {
            var verification = scope.ServiceProvider
                .GetRequiredService<INurseVerificationService>();

            await verification.SuspendAsync(
                open.Nurse.ProfileId,
                "Complaint under investigation.",
                open.ClientId,
                null);
        }

        using (var scope = host.CreateScope())
        {
            var offers = scope.ServiceProvider.GetRequiredService<IOfferService>();

            var exception = await Assert.ThrowsAsync<BusinessException>(
                () => offers.AcceptAsync(open.ClientId, open.Offer.Id));

            Assert.Equal("NURSE_NOT_APPROVED", exception.Code);
            Assert.Equal(403, exception.StatusCode);
        }

        Assert.Equal(0u, await BookingTestHelpers.CountAsync(host));
        Assert.Equal(
            RequestStatus.Open,
            await BookingTestHelpers.GetRequestStatusAsync(host, open.RequestId));
        Assert.Equal(
            OfferStatus.Active,
            await BookingTestHelpers.GetOfferStatusAsync(host, open.Offer.Id));
    }

    [Fact]
    public async Task Accept_RejectsOverlapAndCancellationFreesTheSlot()
    {
        await using var host = await TestHost.CreateAsync();
        var first = await BookingTestHelpers.CreateOpenOfferAsync(host);

        var second = await BookingTestHelpers.CreateOpenOfferAsync(
            host,
            first.ClientId,
            startAt: host.Clock.UtcNow.AddDays(1).AddHours(2));

        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            first.Seed);

        var firstOffer = await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            first.RequestId);
        var secondOffer = await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            second.RequestId);

        var booking = await BookingTestHelpers.AcceptAsync(
            host,
            first.ClientId,
            firstOffer.Id);

        using (var scope = host.CreateScope())
        {
            var offers = scope.ServiceProvider.GetRequiredService<IOfferService>();

            var overlap = await Assert.ThrowsAsync<BusinessException>(
                () => offers.AcceptAsync(second.ClientId, secondOffer.Id));

            Assert.Equal("BOOKING_OVERLAP", overlap.Code);
            Assert.Equal(409, overlap.StatusCode);
        }

        Assert.Equal(1u, await BookingTestHelpers.CountAsync(host));
        Assert.Equal(
            RequestStatus.Open,
            await BookingTestHelpers.GetRequestStatusAsync(host, second.RequestId));
        Assert.Equal(
            OfferStatus.Active,
            await BookingTestHelpers.GetOfferStatusAsync(host, secondOffer.Id));

        var cancelled = await BookingTestHelpers.CancelAsync(
            host,
            first.ClientId,
            AppRoles.Client,
            booking.Id,
            "Change of plans.");

        Assert.Equal(BookingStatus.Cancelled, cancelled.Status);

        var secondBooking = await BookingTestHelpers.AcceptAsync(
            host,
            second.ClientId,
            secondOffer.Id);

        Assert.Equal(second.RequestId, secondBooking.CareRequestId);
        Assert.Equal(2u, await BookingTestHelpers.CountAsync(host));
    }

    [Fact]
    public async Task Accept_ConcurrentAccepts_OnlyOneWins()
    {
        await using var host = await TestHost.CreateAsync();
        var open = await BookingTestHelpers.CreateOpenOfferAsync(host);

        var secondNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            open.Seed);

        var secondOffer = await OfferTestHelpers.SubmitAsync(
            host,
            secondNurse.UserId,
            open.RequestId);

        async Task<(bool Succeeded, int? StatusCode)> TryAcceptAsync(Guid offerId)
        {
            using var scope = host.CreateScope();
            var offers = scope.ServiceProvider.GetRequiredService<IOfferService>();

            try
            {
                await offers.AcceptAsync(open.ClientId, offerId);
                return (true, null);
            }
            catch (BusinessException exception)
            {
                return (false, exception.StatusCode);
            }
        }

        var results = await Task.WhenAll(
            Task.Run(() => TryAcceptAsync(open.Offer.Id)),
            Task.Run(() => TryAcceptAsync(secondOffer.Id)));

        Assert.Equal(1, results.Count(result => result.Succeeded));
        Assert.Contains(
            results,
            result => !result.Succeeded && result.StatusCode == 409);
        Assert.Equal(1u, await BookingTestHelpers.CountAsync(host));
        Assert.Equal(
            RequestStatus.Booked,
            await BookingTestHelpers.GetRequestStatusAsync(host, open.RequestId));
    }

    [Fact]
    public async Task Read_IsRestrictedToPartiesAndListsOnlyOwnBookings()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);
        var outsiderClientId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());
        var outsiderNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            context.Seed);
        var adminUserId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        var clientView = await BookingTestHelpers.GetAsync(
            host,
            context.ClientId,
            AppRoles.Client,
            context.Booking.Id);
        Assert.Equal("12 El Nasr Street, Apt 4", clientView.AddressLine);
        Assert.Equal("Sara Ahmed", clientView.PatientFullName);

        var nurseView = await BookingTestHelpers.GetAsync(
            host,
            context.Nurse.UserId,
            AppRoles.Nurse,
            context.Booking.Id);
        Assert.Equal("12 El Nasr Street, Apt 4", nurseView.AddressLine);
        Assert.Equal("Sara Ahmed", nurseView.PatientFullName);

        var adminView = await BookingTestHelpers.GetAsync(
            host,
            adminUserId,
            AppRoles.Admin,
            context.Booking.Id);
        Assert.Equal(context.Booking.Id, adminView.Id);

        foreach (var (userId, role) in new[]
                 {
                     (outsiderClientId, AppRoles.Client),
                     (outsiderNurse.UserId, AppRoles.Nurse)
                 })
        {
            var exception = await Assert.ThrowsAsync<BusinessException>(
                () => BookingTestHelpers.GetAsync(
                    host,
                    userId,
                    role,
                    context.Booking.Id));

            Assert.Equal("BOOKING_NOT_FOUND", exception.Code);
            Assert.Equal(404, exception.StatusCode);
        }

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();

            var clientList = await bookings.GetMineAsync(
                context.ClientId,
                AppRoles.Client,
                null,
                1,
                20);
            Assert.Equal(1, clientList.Total);
            Assert.Equal(context.Booking.Id, clientList.Items.Single().Id);

            var nurseList = await bookings.GetMineAsync(
                context.Nurse.UserId,
                AppRoles.Nurse,
                null,
                1,
                20);
            Assert.Equal(1, nurseList.Total);
            Assert.Equal(context.Booking.Id, nurseList.Items.Single().Id);

            var outsiderClientList = await bookings.GetMineAsync(
                outsiderClientId,
                AppRoles.Client,
                null,
                1,
                20);
            Assert.Equal(0, outsiderClientList.Total);

            var outsiderNurseList = await bookings.GetMineAsync(
                outsiderNurse.UserId,
                AppRoles.Nurse,
                null,
                1,
                20);
            Assert.Equal(0, outsiderNurseList.Total);

            var completed = await bookings.GetMineAsync(
                context.ClientId,
                AppRoles.Client,
                BookingStatus.Completed,
                1,
                20);
            Assert.Equal(0, completed.Total);

            var invalidStatus = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.GetMineAsync(
                    context.ClientId,
                    AppRoles.Client,
                    (BookingStatus)999,
                    1,
                    20));
            Assert.Equal("VALIDATION_ERROR", invalidStatus.Code);
            Assert.True(invalidStatus.Errors!.ContainsKey("status"));

            var adminList = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.GetMineAsync(
                    adminUserId,
                    AppRoles.Admin,
                    null,
                    1,
                    20));
            Assert.Equal("BOOKING_FORBIDDEN", adminList.Code);
            Assert.Equal(403, adminList.StatusCode);
        }
    }

    [Fact]
    public async Task Lifecycle_FollowsBookingStatusMachine()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();

            var clientStart = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.StartAsync(context.ClientId, context.Booking.Id));
            Assert.Equal("BOOKING_NOT_FOUND", clientStart.Code);

            var prematureClientConfirm = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.ConfirmCompletionAsync(
                    context.ClientId,
                    AppRoles.Client,
                    context.Booking.Id));
            Assert.Equal("INVALID_BOOKING_TRANSITION", prematureClientConfirm.Code);
            Assert.Equal(409, prematureClientConfirm.StatusCode);

            var prematureNurseConfirm = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.ConfirmCompletionAsync(
                    context.Nurse.UserId,
                    AppRoles.Nurse,
                    context.Booking.Id));
            Assert.Equal("INVALID_BOOKING_TRANSITION", prematureNurseConfirm.Code);
        }

        var started = await BookingTestHelpers.StartAsync(
            host,
            context.Nurse.UserId,
            context.Booking.Id);

        Assert.Equal(BookingStatus.InProgress, started.Status);
        Assert.Equal(host.Clock.UtcNow, started.StartedAt);
        Assert.Null(started.CompletedAt);

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();

            var restart = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.StartAsync(context.Nurse.UserId, context.Booking.Id));
            Assert.Equal("INVALID_BOOKING_TRANSITION", restart.Code);
            Assert.Equal(409, restart.StatusCode);
        }

        var nurseConfirmed = await BookingTestHelpers.ConfirmCompletionAsync(
            host,
            context.Nurse.UserId,
            AppRoles.Nurse,
            context.Booking.Id);

        Assert.Equal(BookingStatus.InProgress, nurseConfirmed.Status);
        Assert.NotNull(nurseConfirmed.NurseConfirmedAt);
        Assert.Null(nurseConfirmed.ClientConfirmedAt);
        Assert.Null(nurseConfirmed.CompletedAt);

        var completed = await BookingTestHelpers.ConfirmCompletionAsync(
            host,
            context.ClientId,
            AppRoles.Client,
            context.Booking.Id);

        Assert.Equal(BookingStatus.Completed, completed.Status);
        Assert.NotNull(completed.ClientConfirmedAt);
        Assert.NotNull(completed.NurseConfirmedAt);
        Assert.NotNull(completed.CompletedAt);

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();

            var afterCompleted = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.ConfirmCompletionAsync(
                    context.ClientId,
                    AppRoles.Client,
                    context.Booking.Id));
            Assert.Equal("INVALID_BOOKING_TRANSITION", afterCompleted.Code);
        }
    }

    [Fact]
    public async Task ClientConfirmation_CompletesBookingImmediately()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);

        await BookingTestHelpers.StartAsync(
            host,
            context.Nurse.UserId,
            context.Booking.Id);

        var completed = await BookingTestHelpers.ConfirmCompletionAsync(
            host,
            context.ClientId,
            AppRoles.Client,
            context.Booking.Id);

        Assert.Equal(BookingStatus.Completed, completed.Status);
        Assert.NotNull(completed.ClientConfirmedAt);
        Assert.Null(completed.NurseConfirmedAt);
        Assert.NotNull(completed.CompletedAt);
    }

    [Fact]
    public async Task Cancel_RequiresReasonAndEnforcesPartyAndAdminRules()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);
        var outsiderClientId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());
        var adminUserId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();

            var missingReason = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.CancelAsync(
                    context.ClientId,
                    AppRoles.Client,
                    context.Booking.Id,
                    new CancelBookingRequest { Reason = "   " }));

            Assert.Equal("VALIDATION_ERROR", missingReason.Code);
            Assert.True(missingReason.Errors!.ContainsKey("reason"));

            var outsider = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.CancelAsync(
                    outsiderClientId,
                    AppRoles.Client,
                    context.Booking.Id,
                    new CancelBookingRequest { Reason = "Not mine." }));

            Assert.Equal("BOOKING_NOT_FOUND", outsider.Code);
        }

        var cancelled = await BookingTestHelpers.CancelAsync(
            host,
            context.ClientId,
            AppRoles.Client,
            context.Booking.Id,
            "The patient was admitted to hospital.");

        Assert.Equal(BookingStatus.Cancelled, cancelled.Status);
        Assert.Equal(context.ClientId, cancelled.CancelledByUserId);
        Assert.Equal("The patient was admitted to hospital.", cancelled.CancelReason);
        Assert.NotNull(cancelled.CancelledAt);

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();

            var secondCancel = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.CancelAsync(
                    context.ClientId,
                    AppRoles.Client,
                    context.Booking.Id,
                    new CancelBookingRequest { Reason = "Again." }));

            Assert.Equal("INVALID_BOOKING_TRANSITION", secondCancel.Code);
        }

        var inProgress = await BookingTestHelpers.CreateBookingAsync(host);
        await BookingTestHelpers.StartAsync(
            host,
            inProgress.Nurse.UserId,
            inProgress.Booking.Id);

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();

            var clientInProgress = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.CancelAsync(
                    inProgress.ClientId,
                    AppRoles.Client,
                    inProgress.Booking.Id,
                    new CancelBookingRequest { Reason = "No longer needed." }));
            Assert.Equal("INVALID_BOOKING_TRANSITION", clientInProgress.Code);

            var nurseInProgress = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.CancelAsync(
                    inProgress.Nurse.UserId,
                    AppRoles.Nurse,
                    inProgress.Booking.Id,
                    new CancelBookingRequest { Reason = "No longer needed." }));
            Assert.Equal("INVALID_BOOKING_TRANSITION", nurseInProgress.Code);

            var adminCancelled = await bookings.CancelAsync(
                adminUserId,
                AppRoles.Admin,
                inProgress.Booking.Id,
                new CancelBookingRequest { Reason = "Admin intervention." });
            Assert.Equal(BookingStatus.Cancelled, adminCancelled.Status);
            Assert.Equal(adminUserId, adminCancelled.CancelledByUserId);
        }

        var nurseCancelledContext = await BookingTestHelpers.CreateBookingAsync(host);
        var cancelledByNurse = await BookingTestHelpers.CancelAsync(
            host,
            nurseCancelledContext.Nurse.UserId,
            AppRoles.Nurse,
            nurseCancelledContext.Booking.Id,
            "Emergency at another client.");

        Assert.Equal(BookingStatus.Cancelled, cancelledByNurse.Status);
        Assert.Equal(
            nurseCancelledContext.Nurse.UserId,
            cancelledByNurse.CancelledByUserId);
    }

    [Fact]
    public async Task AutoConfirm_CompletesOldInProgressBookings()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();
            Assert.Equal(0, await bookings.AutoConfirmDueAsync());
        }

        await BookingTestHelpers.StartAsync(
            host,
            context.Nurse.UserId,
            context.Booking.Id);

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();
            Assert.Equal(0, await bookings.AutoConfirmDueAsync());
        }

        host.Clock.Set(
            context.Booking.EndAt.AddHours(24).AddMinutes(-1));

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();
            Assert.Equal(0, await bookings.AutoConfirmDueAsync());
        }

        host.Clock.Set(
            context.Booking.EndAt.AddHours(24).AddMinutes(1));

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();
            Assert.Equal(1, await bookings.AutoConfirmDueAsync());
            Assert.Equal(0, await bookings.AutoConfirmDueAsync());
        }

        var row = await BookingTestHelpers.GetRowAsync(host, context.Booking.Id);
        Assert.Equal(BookingStatus.Completed, row.Status);
        Assert.Equal(host.Clock.UtcNow, row.CompletedAt);
        Assert.Equal(host.Clock.UtcNow, row.UpdatedAt);
    }

    [Fact]
    public async Task Suspend_FlagsFutureBookingsForAdminReview()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);
        var adminUserId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        using (var scope = host.CreateScope())
        {
            var verification = scope.ServiceProvider
                .GetRequiredService<INurseVerificationService>();

            await verification.SuspendAsync(
                context.Nurse.ProfileId,
                "Complaint under investigation.",
                adminUserId,
                null);
        }

        var row = await BookingTestHelpers.GetRowAsync(host, context.Booking.Id);
        Assert.True(row.IsFlaggedForReview);

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();
            var flagged = await bookings.GetFlaggedAsync(1, 20);

            Assert.Equal(1, flagged.Total);
            var item = flagged.Items.Single();
            Assert.Equal(context.Booking.Id, item.Id);
            Assert.Equal("Test Actor", item.ClientFullName);
            Assert.Equal("Test Nurse", item.NurseFullName);
            Assert.Equal("Sara Ahmed", item.PatientFullName);
            Assert.True(item.IsFlaggedForReview);
        }
    }

    [Fact]
    public async Task PatientDocuments_AreAccessibleOnlyToBookedNurse()
    {
        await using var host = await TestHost.CreateAsync();
        var open = await BookingTestHelpers.CreateOpenOfferAsync(host);
        var otherNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            open.Seed);

        var fileId = await PatientTestHelpers.UploadMedicalFileAsync(
            host,
            open.ClientId);

        using (var scope = host.CreateScope())
        {
            var patients = scope.ServiceProvider.GetRequiredService<IPatientService>();
            await patients.AddDocumentAsync(
                open.ClientId,
                open.PatientId,
                new PatientDocumentRequest
                {
                    FileId = fileId,
                    Title = "Care plan"
                });
        }

        using (var scope = host.CreateScope())
        {
            var files = scope.ServiceProvider.GetRequiredService<IFileService>();

            var beforeBooking = await Assert.ThrowsAsync<BusinessException>(
                () => files.DownloadAsync(fileId, open.Nurse.UserId, false));
            Assert.Equal("FILE_FORBIDDEN", beforeBooking.Code);
            Assert.Equal(403, beforeBooking.StatusCode);
        }

        var booking = await BookingTestHelpers.AcceptAsync(
            host,
            open.ClientId,
            open.Offer.Id);

        using (var scope = host.CreateScope())
        {
            var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();

            var documents = await bookings.GetPatientDocumentsAsync(
                open.Nurse.UserId,
                booking.Id);

            var document = Assert.Single(documents);
            Assert.Equal(fileId, document.FileId);
            Assert.Equal("Care plan", document.Title);
            Assert.Equal("document.png", document.FileName);

            var outsider = await Assert.ThrowsAsync<BusinessException>(
                () => bookings.GetPatientDocumentsAsync(
                    otherNurse.UserId,
                    booking.Id));
            Assert.Equal("BOOKING_NOT_FOUND", outsider.Code);
        }

        using (var scope = host.CreateScope())
        {
            var files = scope.ServiceProvider.GetRequiredService<IFileService>();

            await using var download = await files.DownloadAsync(
                fileId,
                open.Nurse.UserId,
                false);
            Assert.Equal("image/png", download.ContentType);
            Assert.True(download.Content.Length > 0);

            var outsider = await Assert.ThrowsAsync<BusinessException>(
                () => files.DownloadAsync(fileId, otherNurse.UserId, false));
            Assert.Equal("FILE_FORBIDDEN", outsider.Code);
        }
    }

    [Fact]
    public async Task PatientGender_CannotChangeWhileBookingIsActive()
    {
        await using var host = await TestHost.CreateAsync();
        var context = await BookingTestHelpers.CreateBookingAsync(host);

        using (var scope = host.CreateScope())
        {
            var patients = scope.ServiceProvider.GetRequiredService<IPatientService>();

            var update = new UpdatePatientRequest
            {
                FullName = "Sara Ahmed",
                Gender = Gender.Male,
                BirthDate = new DateOnly(1958, 2, 14),
                Relation = PatientRelation.Parent,
                CareNotes = "Needs help with mobility."
            };

            var blocked = await Assert.ThrowsAsync<BusinessException>(
                () => patients.UpdateAsync(
                    context.ClientId,
                    context.PatientId,
                    update));

            Assert.Equal("VALIDATION_ERROR", blocked.Code);
            Assert.True(blocked.Errors!.ContainsKey("gender"));
        }

        await BookingTestHelpers.CancelAsync(
            host,
            context.ClientId,
            AppRoles.Client,
            context.Booking.Id,
            "Booking no longer needed.");

        using (var scope = host.CreateScope())
        {
            var patients = scope.ServiceProvider.GetRequiredService<IPatientService>();

            var updated = await patients.UpdateAsync(
                context.ClientId,
                context.PatientId,
                new UpdatePatientRequest
                {
                    FullName = "Sara Ahmed",
                    Gender = Gender.Male,
                    BirthDate = new DateOnly(1958, 2, 14),
                    Relation = PatientRelation.Parent,
                    CareNotes = "Needs help with mobility."
                });

            Assert.Equal(Gender.Male, updated.Gender);
        }
    }
}
