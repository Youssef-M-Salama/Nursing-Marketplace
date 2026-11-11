using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class NurseAuthorizationTests
{
    [Fact]
    public async Task ApprovedNursePolicy_AllowsOnlyApprovedProfiles()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        var adminId = await host.RegisterClientAsync("01000000055");

        await NurseTestHelpers.CreateProfileAsync(host, nurseId);

        host.CurrentUser.UserId = nurseId;
        host.CurrentUser.Role = AppRoles.Nurse;

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                [new Claim(ClaimTypes.Role, AppRoles.Nurse)],
                authenticationType: "Test"));

        using (var scope = host.CreateScope())
        {
            var authorization = scope.ServiceProvider
                .GetRequiredService<IAuthorizationService>();

            var denied = await authorization.AuthorizeAsync(
                principal,
                resource: null,
                AppPolicies.ApprovedNurse);

            Assert.False(denied.Succeeded);
        }

        await NurseTestHelpers.AddLicenseAsync(host, nurseId);

        using (var scope = host.CreateScope())
        {
            var profileService = scope.ServiceProvider
                .GetRequiredService<INurseProfileService>();
            await profileService.SubmitAsync(nurseId);
        }

        using (var scope = host.CreateScope())
        {
            var verification = scope.ServiceProvider
                .GetRequiredService<INurseVerificationService>();
            var profile = await verification.GetNursesAsync(
                new Business.Dtos.Admin.AdminNurseQuery
                {
                    Status = Business.Enums.NurseStatus.Pending
                });

            var profileId = profile.Items.Single().Id;

            await verification.StartReviewAsync(profileId, adminId, null);
            await verification.ApproveAsync(profileId, adminId, null);
        }

        using (var scope = host.CreateScope())
        {
            var authorization = scope.ServiceProvider
                .GetRequiredService<IAuthorizationService>();

            var allowed = await authorization.AuthorizeAsync(
                principal,
                resource: null,
                AppPolicies.ApprovedNurse);

            Assert.True(allowed.Succeeded);
        }
    }

    [Fact]
    public async Task CurrentNurseAccessor_RequiresApprovedStatus()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        var adminId = await host.RegisterClientAsync("01000000055");

        await NurseTestHelpers.CreateProfileAsync(host, nurseId);

        host.CurrentUser.UserId = nurseId;
        host.CurrentUser.Role = AppRoles.Nurse;

        using (var scope = host.CreateScope())
        {
            var accessor = scope.ServiceProvider
                .GetRequiredService<ICurrentNurseAccessor>();

            var exception = await Assert.ThrowsAsync<BusinessException>(
                () => accessor.RequireApprovedAsync());

            Assert.Equal("NURSE_NOT_APPROVED", exception.Code);
            Assert.Equal(403, exception.StatusCode);
        }

        var approved = await NurseTestHelpers.SubmitAndApproveAsync(
            host,
            nurseId,
            adminId);

        using (var scope = host.CreateScope())
        {
            var accessor = scope.ServiceProvider
                .GetRequiredService<ICurrentNurseAccessor>();

            var profile = await accessor.RequireApprovedAsync();

            Assert.Equal(approved.Id, profile.Id);
        }
    }
}
