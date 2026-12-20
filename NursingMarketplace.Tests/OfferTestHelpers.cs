using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Offer;
using NursingMarketplace.Business.Dtos.Request;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

internal static class OfferTestHelpers
{
    public sealed record OpenRequest(
        Guid ClientId,
        Guid PatientId,
        Guid RequestId,
        RequestTestHelpers.SeedShape Seed);

    public static CreateOfferRequest DefaultOffer(
        decimal price = 450m,
        PricingUnit pricingUnit = PricingUnit.Visit)
        => new()
        {
            Price = price,
            PricingUnit = pricingUnit,
            AvailabilityNote = "Available from 8am to 2pm daily.",
            Intro = "Home-care nurse with five years of experience.",
            Notes = "I can assist with mobility exercises."
        };

    public static async Task<OpenRequest> CreateOpenRequestAsync(
        TestHost host,
        Guid? clientId = null,
        Gender gender = Gender.Female,
        RequestTestHelpers.SeedShape? seed = null,
        DateTime? startAt = null)
    {
        var resolvedClientId = clientId
            ?? await host.RegisterClientAsync(RequestTestHelpers.NextPhone());
        var resolvedSeed = seed
            ?? await RequestTestHelpers.GetSeedShapeAsync(host);
        var patient = await RequestTestHelpers.CreatePatientAsync(
            host,
            resolvedClientId,
            gender);
        var request = RequestTestHelpers.CreateRequest(
            patient.Id,
            resolvedSeed,
            startAt ?? host.Clock.UtcNow.AddDays(1));

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ICareRequestService>();

        var created = await service.CreateAsync(resolvedClientId, request);

        return new OpenRequest(
            resolvedClientId,
            patient.Id,
            created.Id,
            resolvedSeed);
    }

    public static async Task<OfferResponse> SubmitAsync(
        TestHost host,
        Guid nurseUserId,
        Guid requestId,
        CreateOfferRequest? request = null)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IOfferService>();

        return await service.SubmitAsync(
            nurseUserId,
            requestId,
            request ?? DefaultOffer());
    }

    public static async Task<uint> CountOffersAsync(TestHost host)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return (uint)await db.Offers.CountAsync();
    }

    public static async Task<uint> CountUsagesAsync(TestHost host)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return (uint)await db.OfferUsages.CountAsync();
    }

    public static async Task<OfferStatus> GetStatusAsync(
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

    public static async Task<OfferStatus?> GetStatusOrNullAsync(
        TestHost host,
        Guid offerId)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.Offers
            .Where(o => o.Id == offerId)
            .Select(o => (OfferStatus?)o.Status)
            .SingleOrDefaultAsync();
    }
}
