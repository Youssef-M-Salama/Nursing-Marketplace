using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class SubscriptionQuotaTests
{
    [Fact]
    public async Task FreeQuotaChange_AppliesImmediately()
    {
        await using var host = await TestHost.CreateAsync();
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female);

        using (var scope = host.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var free = await db.SubscriptionPlans.SingleAsync(p => p.IsFree);
            free.OfferQuota = 3;
            await db.SaveChangesAsync();
        }

        var offerIds = new List<Guid>();
        for (var i = 0; i < 4; i++)
        {
            offerIds.Add(await CreateOfferAsync(host, nurse.ProfileId));
        }

        using (var scope = host.CreateScope())
        {
            var quota = scope.ServiceProvider.GetRequiredService<IQuotaService>();

            for (var i = 0; i < 3; i++)
            {
                await quota.ConsumeAsync(nurse.ProfileId, offerIds[i]);
            }

            var status = await quota.GetStatusAsync(nurse.ProfileId);

            Assert.Equal(3, status.Limit);
            Assert.Equal(3, status.Used);
            Assert.Equal(0, status.Remaining);

            var exception = await Assert.ThrowsAsync<BusinessException>(
                () => quota.ConsumeAsync(
                    nurse.ProfileId,
                    offerIds[3]));

            Assert.Equal("QUOTA_EXCEEDED", exception.Code);
            Assert.Equal(409, exception.StatusCode);
        }
    }

    [Fact]
    public async Task PaidPlanSnapshot_UnaffectedByPlanEdit()
    {
        await using var host = await TestHost.CreateAsync();
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female);
        var adminId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        var monthly = await SubscriptionTestHelpers.GetPlanAsync(host, "Monthly");

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ISubscriptionService>();

            await service.SubscribeAsync(nurse.UserId, monthly.Id);
            await service.GrantAsync(
                nurse.ProfileId,
                monthly.Id,
                adminId,
                null);

            var request = new NursingMarketplace.Business.Dtos.Subscription.SubscriptionPlanRequest
            {
                Name = monthly.Name,
                Price = monthly.Price,
                DurationDays = monthly.DurationDays,
                OfferQuota = 9,
                IsUnlimited = false,
                QuotaPeriod = monthly.QuotaPeriod,
                IsActive = true
            };

            await service.UpdatePlanAsync(
                monthly.Id,
                request,
                adminId,
                null);
        }

        using (var scope = host.CreateScope())
        {
            var quota = scope.ServiceProvider.GetRequiredService<IQuotaService>();
            var status = await quota.GetStatusAsync(nurse.ProfileId);

            Assert.Equal("Monthly", status.PlanName);
            Assert.Equal(5, status.Limit);
            Assert.Equal(QuotaPeriod.PerSubscription, status.Period);
        }
    }

    [Fact]
    public async Task ExpiredPlan_FallsBackToFree()
    {
        await using var host = await TestHost.CreateAsync();
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female);
        var adminId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        var monthly = await SubscriptionTestHelpers.GetPlanAsync(host, "Monthly");

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ISubscriptionService>();

            await service.GrantAsync(
                nurse.ProfileId,
                monthly.Id,
                adminId,
                null);
        }

        host.Clock.Advance(TimeSpan.FromDays(31));

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ISubscriptionService>();
            var quota = scope.ServiceProvider.GetRequiredService<IQuotaService>();

            var expired = await service.ExpireDueAsync();

            Assert.Equal(1, expired);

            var status = await quota.GetStatusAsync(nurse.ProfileId);

            Assert.Equal("Free", status.PlanName);
            Assert.Equal(2, status.Limit);
            Assert.Equal(QuotaPeriod.Daily, status.Period);
        }
    }

    [Fact]
    public async Task DailyQuota_ResetsAtCairoMidnight()
    {
        await using var host = await TestHost.CreateAsync();

        host.Clock.Set(new DateTime(2026, 1, 1, 21, 0, 0, DateTimeKind.Utc));

        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female);

        var offerIds = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            offerIds.Add(await CreateOfferAsync(host, nurse.ProfileId));
        }

        using (var scope = host.CreateScope())
        {
            var quota = scope.ServiceProvider.GetRequiredService<IQuotaService>();

            await quota.ConsumeAsync(nurse.ProfileId, offerIds[0]);
            await quota.ConsumeAsync(nurse.ProfileId, offerIds[1]);

            var beforeReset = await quota.GetStatusAsync(nurse.ProfileId);

            Assert.Equal(2, beforeReset.Used);
            Assert.Equal(
                new DateTime(2026, 1, 1, 22, 0, 0, DateTimeKind.Utc),
                beforeReset.ResetsAt);
        }

        host.Clock.Advance(TimeSpan.FromHours(2));

        using (var newDayScope = host.CreateScope())
        {
            var quota = newDayScope.ServiceProvider
                .GetRequiredService<IQuotaService>();

            var afterReset = await quota.GetStatusAsync(nurse.ProfileId);

            Assert.Equal(0, afterReset.Used);
            Assert.Equal(2, afterReset.Remaining);

            await quota.ConsumeAsync(nurse.ProfileId, offerIds[2]);

            var consumed = await quota.GetStatusAsync(nurse.ProfileId);

            Assert.Equal(1, consumed.Used);
        }
    }

    [Fact]
    public async Task ParallelConsume_LastSlot_OnlyOneSucceeds()
    {
        await using var host = await TestHost.CreateAsync();
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female);

        var offerIds = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            offerIds.Add(await CreateOfferAsync(host, nurse.ProfileId));
        }

        using (var scope = host.CreateScope())
        {
            var quota = scope.ServiceProvider.GetRequiredService<IQuotaService>();
            await quota.ConsumeAsync(nurse.ProfileId, offerIds[0]);
        }

        async Task<bool> TryConsumeAsync(Guid offerId)
        {
            using var scope = host.CreateScope();
            var quota = scope.ServiceProvider.GetRequiredService<IQuotaService>();

            try
            {
                await quota.ConsumeAsync(nurse.ProfileId, offerId);
                return true;
            }
            catch (BusinessException exception)
                when (exception.Code == "QUOTA_EXCEEDED")
            {
                return false;
            }
        }

        var results = await Task.WhenAll(
            Task.Run(() => TryConsumeAsync(offerIds[1])),
            Task.Run(() => TryConsumeAsync(offerIds[2])));

        Assert.Equal(1, results.Count(result => result));
        Assert.Equal(1, results.Count(result => !result));
    }

    private static async Task<Guid> CreateOfferAsync(
        TestHost host,
        Guid nurseProfileId)
    {
        var request = await OfferTestHelpers.CreateOpenRequestAsync(host);

        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var offer = new Offer
        {
            Id = Guid.CreateVersion7(),
            CareRequestId = request.RequestId,
            NurseProfileId = nurseProfileId,
            Price = 100m,
            PricingUnit = PricingUnit.Visit,
            Status = OfferStatus.Active,
            CreatedAt = host.Clock.UtcNow
        };

        db.Offers.Add(offer);
        await db.SaveChangesAsync();

        return offer.Id;
    }
}
