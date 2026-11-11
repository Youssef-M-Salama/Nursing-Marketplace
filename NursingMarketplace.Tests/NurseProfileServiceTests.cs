using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Nurse;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class NurseProfileServiceTests
{
    [Fact]
    public async Task CreateProfile_StartsAsDraftAndReturnsFields()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();

        var profile = await NurseTestHelpers.CreateProfileAsync(host, nurseId);

        Assert.Equal(NurseStatus.Draft, profile.Status);
        Assert.Equal(nurseId, profile.UserId);
        Assert.Equal(Gender.Female, profile.Gender);
        Assert.Equal(5, profile.ExperienceYears);
        Assert.True(profile.CreatedAt > DateTime.MinValue);
    }

    [Fact]
    public async Task CreateProfile_RejectsSecondProfile()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();

        await NurseTestHelpers.CreateProfileAsync(host, nurseId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<INurseProfileService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.CreateAsync(
                nurseId,
                new NurseProfileRequest
                {
                    Gender = Gender.Male,
                    SpecialtyId = 1,
                    GovernorateId = 1
                }));

        Assert.Equal("NURSE_PROFILE_EXISTS", exception.Code);
        Assert.Equal(409, exception.StatusCode);
    }

    [Fact]
    public async Task CreateProfile_AggregatesMissingFields()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<INurseProfileService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.CreateAsync(
                nurseId,
                new NurseProfileRequest
                {
                    ExperienceYears = -1,
                    Education = new string('x', 501)
                }));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.NotNull(exception.Errors);
        Assert.Contains("gender", exception.Errors.Keys);
        Assert.Contains("specialtyId", exception.Errors.Keys);
        Assert.Contains("governorateId", exception.Errors.Keys);
        Assert.Contains("experienceYears", exception.Errors.Keys);
        Assert.Contains("education", exception.Errors.Keys);
    }

    [Fact]
    public async Task Submit_RequiresLicenseDocument()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        await NurseTestHelpers.CreateProfileAsync(host, nurseId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<INurseProfileService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.SubmitAsync(nurseId));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Contains("documents", exception.Errors!.Keys);
    }

    [Fact]
    public async Task Submit_MovesDraftToPending()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        await NurseTestHelpers.CreateProfileAsync(host, nurseId);
        await NurseTestHelpers.AddLicenseAsync(host, nurseId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<INurseProfileService>();

        var profile = await service.SubmitAsync(nurseId);

        Assert.Equal(NurseStatus.Pending, profile.Status);
        Assert.NotNull(profile.SubmittedAt);
    }

    [Fact]
    public async Task SensitiveEditAfterApproval_MovesProfileToUnderReview()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        var adminId = await host.RegisterClientAsync("01000000055");
        await NurseTestHelpers.CreateProfileAsync(host, nurseId);

        var approved = await NurseTestHelpers.SubmitAndApproveAsync(
            host,
            nurseId,
            adminId);

        Assert.Equal(NurseStatus.Approved, approved.Status);

        var request = await NurseTestHelpers.DefaultProfileRequestAsync(host);
        request.Gender = Gender.Male;

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<INurseProfileService>();

        var updated = await service.UpdateAsync(nurseId, request);

        Assert.Equal(NurseStatus.UnderReview, updated.Status);
        Assert.Null(updated.ReviewedByUserId);
        Assert.Null(updated.ReviewedAt);
    }

    [Fact]
    public async Task ReplaceRates_RejectsDuplicateServiceTypeAndUnit()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        await NurseTestHelpers.CreateProfileAsync(host, nurseId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<INurseProfileService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.ReplaceRatesAsync(
                nurseId,
                new[]
                {
                    new NurseRateItem
                    {
                        ServiceType = ServiceType.HourlyVisit,
                        PricingUnit = PricingUnit.Hour,
                        Price = 100
                    },
                    new NurseRateItem
                    {
                        ServiceType = ServiceType.HourlyVisit,
                        PricingUnit = PricingUnit.Hour,
                        Price = 120
                    }
                }));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Contains("rates", exception.Errors!.Keys);
    }

    [Fact]
    public async Task ReplaceAvailability_RejectsEndBeforeStart()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        await NurseTestHelpers.CreateProfileAsync(host, nurseId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<INurseProfileService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.ReplaceAvailabilityAsync(
                nurseId,
                new[]
                {
                    new NurseAvailabilityItem
                    {
                        DayOfWeek = 1,
                        StartTime = new TimeOnly(17, 0),
                        EndTime = new TimeOnly(9, 0)
                    }
                }));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Contains("slots[0].endTime", exception.Errors!.Keys);
    }

    [Fact]
    public async Task ReplaceServices_PersistsSelectedServices()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        await NurseTestHelpers.CreateProfileAsync(host, nurseId);

        int serviceId;

        using (var scope = host.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            serviceId = await db.Services.Select(s => s.Id).FirstAsync();
        }

        using var serviceScope = host.CreateScope();
        var service = serviceScope.ServiceProvider
            .GetRequiredService<INurseProfileService>();

        var profile = await service.ReplaceServicesAsync(
            nurseId,
            new[] { serviceId });

        Assert.Single(profile.Services);
        Assert.Equal(serviceId, profile.Services[0].ServiceId);
    }

    [Fact]
    public async Task AddDocument_RejectsFileOwnedByAnotherUser()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        var otherId = await host.RegisterClientAsync("01000000044");
        await NurseTestHelpers.CreateProfileAsync(host, nurseId);

        var fileId = await NurseTestHelpers.UploadFileAsync(host, otherId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<INurseProfileService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.AddDocumentAsync(
                nurseId,
                new NurseDocumentRequest
                {
                    FileId = fileId,
                    Type = NurseDocumentType.License
                }));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Contains("fileId", exception.Errors!.Keys);
    }
}
