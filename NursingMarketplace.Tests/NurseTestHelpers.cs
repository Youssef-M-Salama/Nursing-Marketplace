using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Files;
using NursingMarketplace.Business.Dtos.Nurse;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

internal static class NurseTestHelpers
{
    public static async Task<(int SpecialtyId, int GovernorateId, int CityId, int ServiceId)>
        GetSeedIdsAsync(TestHost host)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return (
            await db.Specialties.Select(s => s.Id).FirstAsync(),
            await db.Governorates.Select(g => g.Id).FirstAsync(),
            await db.Cities.Select(c => c.Id).FirstAsync(),
            await db.Services.Select(s => s.Id).FirstAsync());
    }

    public static async Task<NurseProfileRequest> DefaultProfileRequestAsync(
        TestHost host)
    {
        var ids = await GetSeedIdsAsync(host);

        return new NurseProfileRequest
        {
            Gender = Gender.Female,
            SpecialtyId = ids.SpecialtyId,
            GovernorateId = ids.GovernorateId,
            ExperienceYears = 5,
            Education = "Bachelor of Nursing",
            Bio = "Experienced home-care nurse."
        };
    }

    public static async Task<NurseProfileResponse> CreateProfileAsync(
        TestHost host,
        Guid nurseUserId,
        NurseProfileRequest? request = null)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<INurseProfileService>();

        return await service.CreateAsync(
            nurseUserId,
            request ?? await DefaultProfileRequestAsync(host));
    }

    public static async Task<Guid> UploadFileAsync(
        TestHost host,
        Guid ownerUserId,
        FilePurpose purpose = FilePurpose.NurseDocument)
    {
        var bytes = new byte[]
        {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52
        };

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFileService>();

        var response = await service.UploadAsync(
            ownerUserId,
            new FileUploadRequest
            {
                Content = new MemoryStream(bytes),
                FileName = "document.png",
                ContentType = "image/png",
                Length = bytes.Length,
                Purpose = purpose
            });

        return response.Id;
    }

    public static async Task<NurseDocumentResponse> AddLicenseAsync(
        TestHost host,
        Guid nurseUserId)
    {
        var fileId = await UploadFileAsync(host, nurseUserId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<INurseProfileService>();

        return await service.AddDocumentAsync(
            nurseUserId,
            new NurseDocumentRequest
            {
                FileId = fileId,
                Type = NurseDocumentType.License,
                Title = "Nursing license"
            });
    }

    public static async Task<AdminNurseDetailResponse> SubmitAndApproveAsync(
        TestHost host,
        Guid nurseUserId,
        Guid adminUserId)
    {
        await AddLicenseAsync(host, nurseUserId);

        using var scope = host.CreateScope();
        var profileService = scope.ServiceProvider
            .GetRequiredService<INurseProfileService>();
        var verificationService = scope.ServiceProvider
            .GetRequiredService<INurseVerificationService>();

        var submitted = await profileService.SubmitAsync(nurseUserId);

        await verificationService.StartReviewAsync(
            submitted.Id,
            adminUserId,
            null);

        return await verificationService.ApproveAsync(
            submitted.Id,
            adminUserId,
            null);
    }
}
