using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Nurse;
using NursingMarketplace.Business.Dtos.Patient;
using NursingMarketplace.Business.Dtos.Request;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

internal static class RequestTestHelpers
{
    private static int _phoneSeed = 61_000_000;

    public sealed record SeedShape(
        int SpecialtyId,
        int ServiceId,
        int GovernorateId,
        int CityId);

    public sealed record ApprovedNurse(
        Guid UserId,
        Guid ProfileId,
        SeedShape Seed);

    public static string NextPhone()
        => $"010{System.Threading.Interlocked.Increment(ref _phoneSeed):D8}";

    public static async Task<SeedShape> GetSeedShapeAsync(TestHost host)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var link = await db.ServiceSpecialties
            .Select(ss => new { ss.ServiceId, ss.SpecialtyId })
            .FirstAsync();

        var city = await db.Cities
            .Select(c => new { c.Id, c.GovernorateId })
            .FirstAsync();

        return new SeedShape(
            link.SpecialtyId,
            link.ServiceId,
            city.GovernorateId,
            city.Id);
    }

    public static async Task<ApprovedNurse> CreateApprovedNurseAsync(
        TestHost host,
        Gender gender,
        SeedShape? seed = null)
    {
        var shape = seed ?? await GetSeedShapeAsync(host);
        var nurseUserId = await host.RegisterNurseAsync(phone: NextPhone());

        await NurseTestHelpers.CreateProfileAsync(
            host,
            nurseUserId,
            new NurseProfileRequest
            {
                Gender = gender,
                SpecialtyId = shape.SpecialtyId,
                GovernorateId = shape.GovernorateId,
                ExperienceYears = 5,
                Education = "Bachelor of Nursing",
                Bio = "Experienced home-care nurse."
            });

        using (var scope = host.CreateScope())
        {
            var profileService = scope.ServiceProvider
                .GetRequiredService<INurseProfileService>();

            await profileService.ReplaceServicesAsync(
                nurseUserId,
                [shape.ServiceId]);

            await profileService.ReplaceAreasAsync(
                nurseUserId,
                [shape.CityId]);

            await profileService.ReplaceAvailabilityAsync(
                nurseUserId,
                FullWeekAvailability());
        }

        var adminUserId = await host.RegisterClientAsync(NextPhone());

        var approved = await NurseTestHelpers.SubmitAndApproveAsync(
            host,
            nurseUserId,
            adminUserId);

        return new ApprovedNurse(nurseUserId, approved.Id, shape);
    }

    public static IReadOnlyList<NurseAvailabilityItem> FullWeekAvailability()
        => Enumerable.Range(0, 7)
            .Select(day => new NurseAvailabilityItem
            {
                DayOfWeek = day,
                StartTime = new TimeOnly(0, 0),
                EndTime = new TimeOnly(23, 59, 59)
            })
            .ToList();

    public static TimeOnly OpeningTime()
        => new(8, 0);

    public static async Task<PatientProfileResponse> CreatePatientAsync(
        TestHost host,
        Guid clientUserId,
        Gender gender = Gender.Female)
    {
        var request = PatientTestHelpers.DefaultCreateRequest();
        request.Gender = gender;

        return await PatientTestHelpers.CreatePatientAsync(
            host,
            clientUserId,
            request);
    }

    public static CreateCareRequestRequest CreateRequest(
        Guid patientProfileId,
        SeedShape seed,
        DateTime startAt)
        => new()
        {
            PatientProfileId = patientProfileId,
            ServiceType = ServiceType.HourlyVisit,
            SpecialtyId = seed.SpecialtyId,
            ServiceId = seed.ServiceId,
            RequiredQualifications = "At least 3 years of experience.",
            GovernorateId = seed.GovernorateId,
            CityId = seed.CityId,
            AddressLine = "12 El Nasr Street, Apt 4",
            Latitude = 30.0444m,
            Longitude = 31.2357m,
            StartAt = startAt,
            EndAt = startAt.AddHours(8),
            ScheduleNotes = "Morning shift.",
            Budget = 750m,
            Instructions = "Assist with mobility."
        };

    public static UpdateCareRequestRequest ToUpdateRequest(
        CreateCareRequestRequest request)
        => new()
        {
            ServiceType = request.ServiceType,
            SpecialtyId = request.SpecialtyId,
            ServiceId = request.ServiceId,
            RequiredQualifications = request.RequiredQualifications,
            GovernorateId = request.GovernorateId,
            CityId = request.CityId,
            AddressLine = request.AddressLine,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            StartAt = request.StartAt,
            EndAt = request.EndAt,
            ScheduleNotes = request.ScheduleNotes,
            Budget = request.Budget,
            Instructions = request.Instructions
        };
}
