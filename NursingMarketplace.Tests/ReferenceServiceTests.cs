using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class ReferenceServiceTests
{
    [Fact]
    public async Task Seed_CreatesExpectedReferenceData_AndIsIdempotent()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Assert.Equal(27, await db.Governorates.CountAsync());
        Assert.True(await db.Cities.CountAsync() >= 80);
        Assert.Equal(8, await db.Specialties.CountAsync());
        Assert.Equal(6, await db.Services.CountAsync());
        Assert.True(await db.ServiceSpecialties.CountAsync() >= 6);

        await ReferenceDataSeeder.SeedAsync(db);

        Assert.Equal(27, await db.Governorates.CountAsync());
        Assert.Equal(8, await db.Specialties.CountAsync());
        Assert.Equal(6, await db.Services.CountAsync());
    }

    [Fact]
    public async Task PublicLists_HideInactiveGovernoratesAndCities()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var reference = scope.ServiceProvider.GetRequiredService<IReferenceService>();
        var admin = scope.ServiceProvider.GetRequiredService<IAdminReferenceService>();
        var actorId = await host.RegisterClientAsync();

        var governorates = await reference.GetGovernoratesAsync();
        var cairo = governorates.Single(g => g.NameEn == "Cairo");

        var cities = await reference.GetCitiesAsync(cairo.Id);
        Assert.NotEmpty(cities);
        var city = cities[0];

        await admin.SetGovernorateActiveAsync(
            cairo.Id, false, actorId, null);

        var visibleGovernorates = await reference.GetGovernoratesAsync();
        Assert.DoesNotContain(visibleGovernorates, g => g.Id == cairo.Id);

        var notFound = await Assert.ThrowsAsync<BusinessException>(
            () => reference.GetCitiesAsync(cairo.Id));
        Assert.Equal("GOVERNORATE_NOT_FOUND", notFound.Code);
        Assert.Equal(404, notFound.StatusCode);

        await admin.SetGovernorateActiveAsync(
            cairo.Id, true, actorId, null);
        await admin.SetCityActiveAsync(
            city.Id, false, actorId, null);

        var visibleCities = await reference.GetCitiesAsync(cairo.Id);
        Assert.DoesNotContain(visibleCities, c => c.Id == city.Id);
    }

    [Fact]
    public async Task PublicLists_HideInactiveSpecialtiesAndServices()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var reference = scope.ServiceProvider.GetRequiredService<IReferenceService>();
        var admin = scope.ServiceProvider.GetRequiredService<IAdminReferenceService>();
        var actorId = await host.RegisterClientAsync();

        var specialty = (await reference.GetSpecialtiesAsync())[0];
        var service = (await reference.GetServicesAsync())[0];

        var filtered = await reference.GetServicesAsync(specialty.Id);
        Assert.All(filtered, item => Assert.Contains(specialty.Id, item.SpecialtyIds));

        await admin.SetSpecialtyActiveAsync(
            specialty.Id, false, actorId, null);

        var visibleSpecialties = await reference.GetSpecialtiesAsync();
        Assert.DoesNotContain(visibleSpecialties, s => s.Id == specialty.Id);

        var servicesAfterSpecialtyDisabled =
            await reference.GetServicesAsync();
        Assert.DoesNotContain(
            servicesAfterSpecialtyDisabled,
            s => s.SpecialtyIds.Contains(specialty.Id));

        var missingSpecialty = await Assert.ThrowsAsync<BusinessException>(
            () => reference.GetServicesAsync(specialty.Id));
        Assert.Equal("SPECIALTY_NOT_FOUND", missingSpecialty.Code);

        await admin.SetServiceActiveAsync(
            service.Id, false, actorId, null);

        var visibleServices = await reference.GetServicesAsync();
        Assert.DoesNotContain(visibleServices, s => s.Id == service.Id);
    }
}
