using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class NurseDirectoryServiceTests
{
    [Fact]
    public async Task PublicProfile_HidesContactDetailsAndDocuments()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync(
            phone: "01000012345",
            email: "nurse@example.com");
        var adminId = await host.RegisterClientAsync("01000000055");

        await NurseTestHelpers.CreateProfileAsync(host, nurseId);
        var approved = await NurseTestHelpers.SubmitAndApproveAsync(
            host,
            nurseId,
            adminId);

        string phone;

        using (var scope = host.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            phone = await db.Users
                .Where(u => u.Id == nurseId)
                .Select(u => u.PhoneNumber!)
                .SingleAsync();
        }

        using var directoryScope = host.CreateScope();
        var directory = directoryScope.ServiceProvider
            .GetRequiredService<INurseDirectoryService>();

        var profile = await directory.GetPublicProfileAsync(approved.Id);
        var json = JsonSerializer.Serialize(profile);

        Assert.Equal(approved.Id, profile.Id);
        Assert.DoesNotContain(phone, json);
        Assert.DoesNotContain("nurse@example.com", json);
        Assert.DoesNotContain("document.png", json);
    }

    [Fact]
    public async Task PublicProfile_IsNotVisibleUntilApproved()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        var profile = await NurseTestHelpers.CreateProfileAsync(host, nurseId);

        using var scope = host.CreateScope();
        var directory = scope.ServiceProvider
            .GetRequiredService<INurseDirectoryService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => directory.GetPublicProfileAsync(profile.Id));

        Assert.Equal("NURSE_NOT_FOUND", exception.Code);
        Assert.Equal(404, exception.StatusCode);
    }

    [Fact]
    public async Task SuspendedNurse_IsHiddenFromPublicProfile()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        var adminId = await host.RegisterClientAsync("01000000055");

        await NurseTestHelpers.CreateProfileAsync(host, nurseId);
        var approved = await NurseTestHelpers.SubmitAndApproveAsync(
            host,
            nurseId,
            adminId);

        using (var scope = host.CreateScope())
        {
            var verification = scope.ServiceProvider
                .GetRequiredService<INurseVerificationService>();

            await verification.SuspendAsync(
                approved.Id,
                "Policy violation.",
                adminId,
                null);
        }

        using var directoryScope = host.CreateScope();
        var directory = directoryScope.ServiceProvider
            .GetRequiredService<INurseDirectoryService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => directory.GetPublicProfileAsync(approved.Id));

        Assert.Equal("NURSE_NOT_FOUND", exception.Code);
        Assert.Equal(NurseStatus.Suspended, (await GetStatusAsync(host, approved.Id)));
    }

    private static async Task<NurseStatus> GetStatusAsync(
        TestHost host,
        Guid profileId)
    {
        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.NurseProfiles
            .Where(p => p.Id == profileId)
            .Select(p => p.Status)
            .SingleAsync();
    }
}
