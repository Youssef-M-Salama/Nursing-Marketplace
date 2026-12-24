using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Booking;
using NursingMarketplace.Business.Dtos.Offer;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

internal static class BookingTestHelpers
{
    public sealed record OpenOffer(
        Guid ClientId,
        Guid PatientId,
        Guid RequestId,
        RequestTestHelpers.SeedShape Seed,
        RequestTestHelpers.ApprovedNurse Nurse,
        OfferResponse Offer);

    public sealed record BookingContext(
        Guid ClientId,
        Guid PatientId,
        Guid RequestId,
        RequestTestHelpers.SeedShape Seed,
        RequestTestHelpers.ApprovedNurse Nurse,
        Guid OfferId,
        BookingResponse Booking);

    public static async Task<OpenOffer> CreateOpenOfferAsync(
        TestHost host,
        Guid? clientId = null,
        Gender gender = Gender.Female,
        RequestTestHelpers.SeedShape? seed = null,
        DateTime? startAt = null,
        decimal price = 450m)
    {
        var open = await OfferTestHelpers.CreateOpenRequestAsync(
            host,
            clientId,
            gender,
            seed,
            startAt);

        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            gender,
            open.Seed);

        var offer = await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            open.RequestId,
            OfferTestHelpers.DefaultOffer(price));

        return new OpenOffer(
            open.ClientId,
            open.PatientId,
            open.RequestId,
            open.Seed,
            nurse,
            offer);
    }

    public static async Task<BookingContext> CreateBookingAsync(
        TestHost host,
        Guid? clientId = null,
        Gender gender = Gender.Female,
        DateTime? startAt = null,
        decimal price = 450m)
    {
        var open = await CreateOpenOfferAsync(
            host,
            clientId,
            gender,
            startAt: startAt,
            price: price);

        var booking = await AcceptAsync(host, open.ClientId, open.Offer.Id);

        return new BookingContext(
            open.ClientId,
            open.PatientId,
            open.RequestId,
            open.Seed,
            open.Nurse,
            open.Offer.Id,
            booking);
    }

    public static async Task<BookingResponse> AcceptAsync(
        TestHost host,
        Guid clientUserId,
        Guid offerId)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IOfferService>();

        return await service.AcceptAsync(clientUserId, offerId);
    }

    public static async Task<BookingResponse> GetAsync(
        TestHost host,
        Guid userId,
        string role,
        Guid bookingId)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IBookingService>();

        return await service.GetAsync(userId, role, bookingId);
    }

    public static async Task<BookingResponse> StartAsync(
        TestHost host,
        Guid nurseUserId,
        Guid bookingId)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IBookingService>();

        return await service.StartAsync(nurseUserId, bookingId);
    }

    public static async Task<BookingResponse> ConfirmCompletionAsync(
        TestHost host,
        Guid userId,
        string role,
        Guid bookingId)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IBookingService>();

        return await service.ConfirmCompletionAsync(userId, role, bookingId);
    }

    public static async Task<BookingResponse> CancelAsync(
        TestHost host,
        Guid userId,
        string role,
        Guid bookingId,
        string? reason = "The patient was admitted to hospital.")
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IBookingService>();

        return await service.CancelAsync(
            userId,
            role,
            bookingId,
            new CancelBookingRequest { Reason = reason });
    }

    public static async Task<Booking> GetRowAsync(
        TestHost host,
        Guid bookingId)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.Bookings
            .AsNoTracking()
            .SingleAsync(b => b.Id == bookingId);
    }

    public static async Task<uint> CountAsync(TestHost host)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return (uint)await db.Bookings.CountAsync();
    }

    public static async Task<OfferStatus> GetOfferStatusAsync(
        TestHost host,
        Guid offerId)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.Offers
            .Where(o => o.Id == offerId)
            .Select(o => o.Status)
            .SingleAsync();
    }

    public static async Task<RequestStatus> GetRequestStatusAsync(
        TestHost host,
        Guid requestId)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.CareRequests
            .Where(r => r.Id == requestId)
            .Select(r => r.Status)
            .SingleAsync();
    }
}
