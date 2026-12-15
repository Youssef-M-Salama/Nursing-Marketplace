using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Subscription;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class SubscriptionServiceTests
{
    [Fact]
    public async Task Approval_CreatesFreeSubscription()
    {
        await using var host = await TestHost.CreateAsync();
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female);

        var freePlan = await SubscriptionTestHelpers.GetFreePlanAsync(host);

        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var subscription = await db.NurseSubscriptions.SingleAsync(
            s => s.NurseProfileId == nurse.ProfileId
                && s.Status == SubscriptionStatus.Active
                && s.PlanId == freePlan.Id);

        Assert.Null(subscription.EndsAt);
        Assert.Equal(2, subscription.OfferQuota);
        Assert.Equal(QuotaPeriod.Daily, subscription.QuotaPeriod);
    }

    [Fact]
    public async Task CreatePlan_AggregatesValidationErrors()
    {
        await using var host = await TestHost.CreateAsync();
        await RequestTestHelpers.CreateApprovedNurseAsync(host, Gender.Female);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ISubscriptionService>();
        var actorId = Guid.CreateVersion7();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.CreatePlanAsync(
                new SubscriptionPlanRequest
                {
                    Name = " ",
                    Price = -1,
                    DurationDays = 0,
                    OfferQuota = 0,
                    IsUnlimited = false,
                    QuotaPeriod = (QuotaPeriod)999
                },
                actorId,
                null));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.NotNull(exception.Errors);
        Assert.Contains("name", exception.Errors!.Keys);
        Assert.Contains("price", exception.Errors.Keys);
        Assert.Contains("durationDays", exception.Errors.Keys);
        Assert.Contains("offerQuota", exception.Errors.Keys);
        Assert.Contains("quotaPeriod", exception.Errors.Keys);
    }

    [Fact]
    public async Task Subscribe_CreatesPendingPaymentSubscription()
    {
        await using var host = await TestHost.CreateAsync();
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female);

        var monthly = await SubscriptionTestHelpers.GetPlanAsync(host, "Monthly");

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ISubscriptionService>();

        var subscription = await service.SubscribeAsync(
            nurse.UserId,
            monthly.Id);

        Assert.Equal(SubscriptionStatus.PendingPayment, subscription.Status);
        Assert.Equal(monthly.Name, subscription.PlanName);
        Assert.Equal(monthly.OfferQuota, subscription.OfferQuota);
        Assert.NotNull(subscription.EndsAt);
    }

    [Fact]
    public async Task AdminGrant_ActivatesSubscriptionAndAudits()
    {
        await using var host = await TestHost.CreateAsync();
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female);
        var adminId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        var monthly = await SubscriptionTestHelpers.GetPlanAsync(host, "Monthly");

        Guid subscriptionId;

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ISubscriptionService>();

            await service.SubscribeAsync(nurse.UserId, monthly.Id);

            var granted = await service.GrantAsync(
                nurse.ProfileId,
                monthly.Id,
                adminId,
                "127.0.0.1");

            subscriptionId = granted.Id;

            Assert.Equal(SubscriptionStatus.Active, granted.Status);
            Assert.Equal(monthly.Name, granted.PlanName);
        }

        using var auditScope = host.CreateScope();
        var db = auditScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var audit = await db.AuditLogs.SingleAsync(
            log => log.Action == "Admin.NurseSubscriptionGranted"
                && log.ActorUserId == adminId);

        Assert.Equal(subscriptionId, audit.EntityId);
    }

    [Fact]
    public async Task Cancel_FreeSubscription_IsRejected()
    {
        await using var host = await TestHost.CreateAsync();
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ISubscriptionService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.CancelAsync(nurse.UserId));

        Assert.Equal("CANNOT_CANCEL_FREE_SUBSCRIPTION", exception.Code);
        Assert.Equal(409, exception.StatusCode);
    }
}
