using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Nurse;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class NurseVerificationServiceTests
{
    [Fact]
    public async Task ReviewFlow_MovesProfileFromPendingToApproved()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        var adminId = await host.RegisterClientAsync("01000000055");

        await NurseTestHelpers.CreateProfileAsync(host, nurseId);
        await NurseTestHelpers.AddLicenseAsync(host, nurseId);

        Guid profileId;

        using (var scope = host.CreateScope())
        {
            var profileService = scope.ServiceProvider
                .GetRequiredService<INurseProfileService>();
            var submitted = await profileService.SubmitAsync(nurseId);
            profileId = submitted.Id;
        }

        using (var scope = host.CreateScope())
        {
            var verification = scope.ServiceProvider
                .GetRequiredService<INurseVerificationService>();

            var pending = await verification.GetNursesAsync(
                new AdminNurseQuery { Status = NurseStatus.Pending });

            Assert.Contains(pending.Items, item => item.Id == profileId);

            var reviewing = await verification.StartReviewAsync(
                profileId,
                adminId,
                "127.0.0.1");

            Assert.Equal(NurseStatus.UnderReview, reviewing.Status);

            var approved = await verification.ApproveAsync(
                profileId,
                adminId,
                "127.0.0.1");

            Assert.Equal(NurseStatus.Approved, approved.Status);
            Assert.Equal(adminId, approved.ReviewedByUserId);
            Assert.NotNull(approved.ReviewedAt);
        }

        using var auditScope = host.CreateScope();
        var db = auditScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var audit = await db.AuditLogs.SingleAsync(
            log => log.Action == "Admin.NurseApproved"
                && log.ActorUserId == adminId);

        Assert.Equal(profileId, audit.EntityId);
    }

    [Fact]
    public async Task Approve_FromPending_IsRejected()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        var adminId = await host.RegisterClientAsync("01000000055");

        await NurseTestHelpers.CreateProfileAsync(host, nurseId);
        await NurseTestHelpers.AddLicenseAsync(host, nurseId);

        using var scope = host.CreateScope();
        var profileService = scope.ServiceProvider
            .GetRequiredService<INurseProfileService>();
        var verification = scope.ServiceProvider
            .GetRequiredService<INurseVerificationService>();

        var submitted = await profileService.SubmitAsync(nurseId);

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => verification.ApproveAsync(
                submitted.Id,
                adminId,
                null));

        Assert.Equal("NURSE_INVALID_STATUS", exception.Code);
        Assert.Equal(409, exception.StatusCode);
    }

    [Fact]
    public async Task Reject_RequiresReasonAndAllowsResubmission()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        var adminId = await host.RegisterClientAsync("01000000055");

        await NurseTestHelpers.CreateProfileAsync(host, nurseId);
        await NurseTestHelpers.AddLicenseAsync(host, nurseId);

        Guid profileId;

        using (var scope = host.CreateScope())
        {
            var profileService = scope.ServiceProvider
                .GetRequiredService<INurseProfileService>();
            var submitted = await profileService.SubmitAsync(nurseId);
            profileId = submitted.Id;
        }

        using (var scope = host.CreateScope())
        {
            var verification = scope.ServiceProvider
                .GetRequiredService<INurseVerificationService>();

            await verification.StartReviewAsync(profileId, adminId, null);

            var invalid = await Assert.ThrowsAsync<BusinessException>(
                () => verification.RejectAsync(
                    profileId,
                    " ",
                    adminId,
                    null));

            Assert.Equal("VALIDATION_ERROR", invalid.Code);
            Assert.Contains("reason", invalid.Errors!.Keys);

            var rejected = await verification.RejectAsync(
                profileId,
                "Expired license.",
                adminId,
                null);

            Assert.Equal(NurseStatus.Rejected, rejected.Status);
            Assert.Equal("Expired license.", rejected.RejectionReason);
        }

        using var resubmitScope = host.CreateScope();
        var resubmitService = resubmitScope.ServiceProvider
            .GetRequiredService<INurseProfileService>();

        var resubmitted = await resubmitService.SubmitAsync(nurseId);

        Assert.Equal(NurseStatus.Pending, resubmitted.Status);
        Assert.Null(resubmitted.RejectionReason);
    }

    [Fact]
    public async Task SuspendAndUnsuspend_ChangeStatus()
    {
        await using var host = await TestHost.CreateAsync();
        var nurseId = await host.RegisterNurseAsync();
        var adminId = await host.RegisterClientAsync("01000000055");

        await NurseTestHelpers.CreateProfileAsync(host, nurseId);
        var approved = await NurseTestHelpers.SubmitAndApproveAsync(
            host,
            nurseId,
            adminId);

        using var scope = host.CreateScope();
        var verification = scope.ServiceProvider
            .GetRequiredService<INurseVerificationService>();

        var suspended = await verification.SuspendAsync(
            approved.Id,
            "Policy violation.",
            adminId,
            null);

        Assert.Equal(NurseStatus.Suspended, suspended.Status);
        Assert.Equal("Policy violation.", suspended.SuspensionReason);

        var reinstated = await verification.UnsuspendAsync(
            approved.Id,
            adminId,
            null);

        Assert.Equal(NurseStatus.Approved, reinstated.Status);
        Assert.Null(reinstated.SuspensionReason);
    }
}
