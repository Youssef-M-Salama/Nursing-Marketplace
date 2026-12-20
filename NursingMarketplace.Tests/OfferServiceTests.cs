using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Nurse;
using NursingMarketplace.Business.Dtos.Offer;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class OfferServiceTests
{
    [Fact]
    public async Task Submit_CreatesActiveOfferAndConsumesQuota()
    {
        await using var host = await TestHost.CreateAsync();
        var request = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request.Seed);

        var offer = await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            request.RequestId,
            OfferTestHelpers.DefaultOffer(450m, PricingUnit.Shift));

        Assert.Equal(request.RequestId, offer.CareRequestId);
        Assert.Equal(nurse.ProfileId, offer.NurseProfileId);
        Assert.Equal(450m, offer.Price);
        Assert.Equal(PricingUnit.Shift, offer.PricingUnit);
        Assert.Equal(OfferStatus.Active, offer.Status);
        Assert.Null(offer.UpdatedAt);
        Assert.Equal(1u, await OfferTestHelpers.CountOffersAsync(host));
        Assert.Equal(1u, await OfferTestHelpers.CountUsagesAsync(host));

        using var scope = host.CreateScope();
        var quota = scope.ServiceProvider.GetRequiredService<IQuotaService>();
        var status = await quota.GetStatusAsync(nurse.ProfileId);

        Assert.Equal(1, status.Used);
        Assert.Equal(1, status.Remaining);
        Assert.Equal(status.Limit - 1, status.Used);
    }

    [Fact]
    public async Task Submit_AggregatesValidationErrors()
    {
        await using var host = await TestHost.CreateAsync();
        var request = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request.Seed);

        var invalid = new CreateOfferRequest
        {
            Price = 0m,
            PricingUnit = null,
            AvailabilityNote = new string('a', 501),
            Intro = new string('b', 1001),
            Notes = new string('c', 1001)
        };

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IOfferService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.SubmitAsync(nurse.UserId, request.RequestId, invalid));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Equal(400, exception.StatusCode);

        var errors = exception.Errors!;
        Assert.True(errors.ContainsKey("price"));
        Assert.True(errors.ContainsKey("pricingUnit"));
        Assert.True(errors.ContainsKey("availabilityNote"));
        Assert.True(errors.ContainsKey("intro"));
        Assert.True(errors.ContainsKey("notes"));
        Assert.Equal(0u, await OfferTestHelpers.CountOffersAsync(host));
        Assert.Equal(0u, await OfferTestHelpers.CountUsagesAsync(host));
    }

    [Fact]
    public async Task Submit_EligibilityFailures_DoNotCreateOfferOrConsumeQuota()
    {
        await using var host = await TestHost.CreateAsync();
        var request = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var seed = request.Seed;

        var maleNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Male,
            seed);

        int altSpecialtyId;
        int altServiceId;
        int altCityId;
        int altGovernorateId;

        using (var scope = host.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var link = await db.ServiceSpecialties
                .Where(ss => ss.SpecialtyId != seed.SpecialtyId)
                .Select(ss => new { ss.SpecialtyId, ss.ServiceId })
                .FirstAsync();

            var city = await db.Cities
                .Where(c => c.GovernorateId != seed.GovernorateId)
                .Select(c => new { c.Id, c.GovernorateId })
                .FirstAsync();

            altSpecialtyId = link.SpecialtyId;
            altServiceId = link.ServiceId;
            altCityId = city.Id;
            altGovernorateId = city.GovernorateId;
        }

        var areaNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            new RequestTestHelpers.SeedShape(
                seed.SpecialtyId,
                seed.ServiceId,
                altGovernorateId,
                altCityId));

        var qualificationNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            new RequestTestHelpers.SeedShape(
                altSpecialtyId,
                altServiceId,
                seed.GovernorateId,
                seed.CityId));

        var unavailableNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            seed);

        using (var scope = host.CreateScope())
        {
            var profileService = scope.ServiceProvider
                .GetRequiredService<INurseProfileService>();

            await profileService.ReplaceAvailabilityAsync(
                unavailableNurse.UserId,
                Enumerable.Range(0, 7)
                    .Select(day => new NurseAvailabilityItem
                    {
                        DayOfWeek = day,
                        StartTime = new TimeOnly(0, 0),
                        EndTime = new TimeOnly(0, 30)
                    })
                    .ToList());
        }

        using var testScope = host.CreateScope();
        var service = testScope.ServiceProvider
            .GetRequiredService<IOfferService>();

        var mismatched = await Assert.ThrowsAsync<BusinessException>(
            () => service.SubmitAsync(
                maleNurse.UserId,
                request.RequestId,
                OfferTestHelpers.DefaultOffer()));
        Assert.Equal("GENDER_MISMATCH", mismatched.Code);
        Assert.Equal(403, mismatched.StatusCode);

        var area = await Assert.ThrowsAsync<BusinessException>(
            () => service.SubmitAsync(
                areaNurse.UserId,
                request.RequestId,
                OfferTestHelpers.DefaultOffer()));
        Assert.Equal("AREA_NOT_COVERED", area.Code);
        Assert.Equal(403, area.StatusCode);

        var qualification = await Assert.ThrowsAsync<BusinessException>(
            () => service.SubmitAsync(
                qualificationNurse.UserId,
                request.RequestId,
                OfferTestHelpers.DefaultOffer()));
        Assert.Equal("NOT_QUALIFIED", qualification.Code);
        Assert.Equal(403, qualification.StatusCode);

        var unavailable = await Assert.ThrowsAsync<BusinessException>(
            () => service.SubmitAsync(
                unavailableNurse.UserId,
                request.RequestId,
                OfferTestHelpers.DefaultOffer()));
        Assert.Equal("NOT_AVAILABLE", unavailable.Code);
        Assert.Equal(409, unavailable.StatusCode);

        using (var scope = host.CreateScope())
        {
            var careRequests = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            await careRequests.CancelAsync(
                request.ClientId,
                request.RequestId);
        }

        var closedNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            seed);

        using var secondScope = host.CreateScope();
        var secondService = secondScope.ServiceProvider
            .GetRequiredService<IOfferService>();

        var closed = await Assert.ThrowsAsync<BusinessException>(
            () => secondService.SubmitAsync(
                closedNurse.UserId,
                request.RequestId,
                OfferTestHelpers.DefaultOffer()));
        Assert.Equal("REQUEST_CLOSED", closed.Code);
        Assert.Equal(409, closed.StatusCode);

        Assert.Equal(0u, await OfferTestHelpers.CountOffersAsync(host));
        Assert.Equal(0u, await OfferTestHelpers.CountUsagesAsync(host));
    }

    [Fact]
    public async Task Submit_RequiresApprovedNurse()
    {
        await using var host = await TestHost.CreateAsync();
        var request = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var draftUserId = await host.RegisterNurseAsync(
            phone: RequestTestHelpers.NextPhone());

        await NurseTestHelpers.CreateProfileAsync(host, draftUserId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IOfferService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.SubmitAsync(
                draftUserId,
                request.RequestId,
                OfferTestHelpers.DefaultOffer()));

        Assert.Equal("NURSE_NOT_APPROVED", exception.Code);
        Assert.Equal(403, exception.StatusCode);
        Assert.Equal(0u, await OfferTestHelpers.CountOffersAsync(host));
        Assert.Equal(0u, await OfferTestHelpers.CountUsagesAsync(host));
    }

    [Fact]
    public async Task Submit_DuplicateActiveOffer_ReturnsConflictWithoutExtraQuota()
    {
        await using var host = await TestHost.CreateAsync();
        var request = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request.Seed);

        await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            request.RequestId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IOfferService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.SubmitAsync(
                nurse.UserId,
                request.RequestId,
                OfferTestHelpers.DefaultOffer(400m)));

        Assert.Equal("OFFER_DUPLICATE", exception.Code);
        Assert.Equal(409, exception.StatusCode);
        Assert.Equal(1u, await OfferTestHelpers.CountOffersAsync(host));
        Assert.Equal(1u, await OfferTestHelpers.CountUsagesAsync(host));

        using var quotaScope = host.CreateScope();
        var quota = quotaScope.ServiceProvider.GetRequiredService<IQuotaService>();
        var status = await quota.GetStatusAsync(nurse.ProfileId);

        Assert.Equal(1, status.Used);
    }

    [Fact]
    public async Task Submit_QuotaExceeded_RollsBackOfferAndCreatesNoUsage()
    {
        await using var host = await TestHost.CreateAsync();
        var request1 = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var request2 = await OfferTestHelpers.CreateOpenRequestAsync(
            host,
            clientId: request1.ClientId);
        var request3 = await OfferTestHelpers.CreateOpenRequestAsync(
            host,
            clientId: request1.ClientId);
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request1.Seed);

        await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            request1.RequestId);
        await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            request2.RequestId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IOfferService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.SubmitAsync(
                nurse.UserId,
                request3.RequestId,
                OfferTestHelpers.DefaultOffer()));

        Assert.Equal("QUOTA_EXCEEDED", exception.Code);
        Assert.Equal(409, exception.StatusCode);
        Assert.Equal(2u, await OfferTestHelpers.CountOffersAsync(host));
        Assert.Equal(2u, await OfferTestHelpers.CountUsagesAsync(host));

        using var dbScope = host.CreateScope();
        var db = dbScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Assert.False(await db.Offers.AnyAsync(
            o => o.CareRequestId == request3.RequestId));

        using var quotaScope = host.CreateScope();
        var quota = quotaScope.ServiceProvider.GetRequiredService<IQuotaService>();
        var status = await quota.GetStatusAsync(nurse.ProfileId);

        Assert.Equal(2, status.Used);
        Assert.Equal(0, status.Remaining);
    }

    [Fact]
    public async Task Submit_ConcurrentDuplicates_OnlyOneWins()
    {
        await using var host = await TestHost.CreateAsync();
        var request = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request.Seed);

        async Task<bool> TrySubmitAsync()
        {
            using var scope = host.CreateScope();
            var service = scope.ServiceProvider
                .GetRequiredService<IOfferService>();

            try
            {
                await service.SubmitAsync(
                    nurse.UserId,
                    request.RequestId,
                    OfferTestHelpers.DefaultOffer());
                return true;
            }
            catch (BusinessException exception)
                when (exception.Code == "OFFER_DUPLICATE")
            {
                return false;
            }
        }

        var results = await Task.WhenAll(
            Task.Run(TrySubmitAsync),
            Task.Run(TrySubmitAsync));

        Assert.Equal(1, results.Count(won => won));
        Assert.Equal(1u, await OfferTestHelpers.CountOffersAsync(host));
        Assert.Equal(1u, await OfferTestHelpers.CountUsagesAsync(host));
    }

    [Fact]
    public async Task Update_EditsOnlyOwnActiveOffer()
    {
        await using var host = await TestHost.CreateAsync();
        var request = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request.Seed);
        var otherNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request.Seed);

        var offer = await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            request.RequestId);

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<IOfferService>();

            var invalid = new UpdateOfferRequest
            {
                Price = 0m,
                PricingUnit = null,
                AvailabilityNote = new string('a', 501)
            };

            var validation = await Assert.ThrowsAsync<BusinessException>(
                () => service.UpdateAsync(nurse.UserId, offer.Id, invalid));

            Assert.Equal("VALIDATION_ERROR", validation.Code);
            Assert.True(validation.Errors!.ContainsKey("price"));
            Assert.True(validation.Errors.ContainsKey("pricingUnit"));
            Assert.True(validation.Errors.ContainsKey("availabilityNote"));
        }

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<IOfferService>();

            var otherException = await Assert.ThrowsAsync<BusinessException>(
                () => service.UpdateAsync(
                    otherNurse.UserId,
                    offer.Id,
                    new UpdateOfferRequest
                    {
                        Price = 500m,
                        PricingUnit = PricingUnit.Visit
                    }));

            Assert.Equal("OFFER_NOT_FOUND", otherException.Code);
            Assert.Equal(404, otherException.StatusCode);

            var updated = await service.UpdateAsync(
                nurse.UserId,
                offer.Id,
                new UpdateOfferRequest
                {
                    Price = 550m,
                    PricingUnit = PricingUnit.Shift,
                    AvailabilityNote = "Evening shift.",
                    Intro = "Updated intro.",
                    Notes = "Updated notes."
                });

            Assert.Equal(550m, updated.Price);
            Assert.Equal(PricingUnit.Shift, updated.PricingUnit);
            Assert.Equal("Evening shift.", updated.AvailabilityNote);
            Assert.Equal("Updated intro.", updated.Intro);
            Assert.Equal("Updated notes.", updated.Notes);
            Assert.Equal(OfferStatus.Active, updated.Status);
            Assert.NotNull(updated.UpdatedAt);
        }

        using var dbScope = host.CreateScope();
        var db = dbScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var persisted = await db.Offers.SingleAsync(o => o.Id == offer.Id);

        Assert.Equal(550m, persisted.Price);
        Assert.Equal(PricingUnit.Shift, persisted.PricingUnit);

        using var withdrawScope = host.CreateScope();
        var withdrawService = withdrawScope.ServiceProvider
            .GetRequiredService<IOfferService>();

        var otherWithdraw = await Assert.ThrowsAsync<BusinessException>(
            () => withdrawService.WithdrawAsync(otherNurse.UserId, offer.Id));

        Assert.Equal("OFFER_NOT_FOUND", otherWithdraw.Code);

        await withdrawService.WithdrawAsync(nurse.UserId, offer.Id);

        var inactive = await Assert.ThrowsAsync<BusinessException>(
            () => withdrawService.UpdateAsync(
                nurse.UserId,
                offer.Id,
                new UpdateOfferRequest
                {
                    Price = 600m,
                    PricingUnit = PricingUnit.Shift
                }));

        Assert.Equal("OFFER_NOT_ACTIVE", inactive.Code);
        Assert.Equal(409, inactive.StatusCode);
    }

    [Fact]
    public async Task Withdraw_KeepsQuotaUsedByDefaultAndAllowsResubmission()
    {
        await using var host = await TestHost.CreateAsync();
        var request = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request.Seed);

        var offer = await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            request.RequestId);

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<IOfferService>();

            var result = await service.WithdrawAsync(
                nurse.UserId,
                offer.Id);

            Assert.Equal("Offer withdrawn.", result.Message);

            var again = await Assert.ThrowsAsync<BusinessException>(
                () => service.WithdrawAsync(nurse.UserId, offer.Id));

            Assert.Equal("OFFER_NOT_ACTIVE", again.Code);
            Assert.Equal(409, again.StatusCode);
        }

        Assert.Equal(
            OfferStatus.Withdrawn,
            await OfferTestHelpers.GetStatusAsync(host, offer.Id));
        Assert.Equal(1u, await OfferTestHelpers.CountUsagesAsync(host));

        using (var quotaScope = host.CreateScope())
        {
            var quota = quotaScope.ServiceProvider
                .GetRequiredService<IQuotaService>();
            var status = await quota.GetStatusAsync(nurse.ProfileId);

            Assert.Equal(1, status.Used);
            Assert.Equal(1, status.Remaining);
        }

        var replacement = await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            request.RequestId,
            OfferTestHelpers.DefaultOffer(500m));

        Assert.Equal(OfferStatus.Active, replacement.Status);
        Assert.Equal(2u, await OfferTestHelpers.CountOffersAsync(host));
        Assert.Equal(2u, await OfferTestHelpers.CountUsagesAsync(host));
    }

    [Fact]
    public async Task Withdraw_RefundsQuotaWhenSettingEnabled()
    {
        await using var host = await TestHost.CreateAsync();
        var request = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request.Seed);

        using (var scope = host.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var setting = await db.PlatformSettings.SingleAsync(
                s => s.Key == PlatformSettingKeys.QuotaRefundOnWithdraw);

            setting.Value = "true";
            await db.SaveChangesAsync();
        }

        var offer = await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            request.RequestId);

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<IOfferService>();

            await service.WithdrawAsync(nurse.UserId, offer.Id);
        }

        Assert.Equal(
            OfferStatus.Withdrawn,
            await OfferTestHelpers.GetStatusAsync(host, offer.Id));
        Assert.Equal(0u, await OfferTestHelpers.CountUsagesAsync(host));

        using var quotaScope = host.CreateScope();
        var quota = quotaScope.ServiceProvider
            .GetRequiredService<IQuotaService>();
        var status = await quota.GetStatusAsync(nurse.ProfileId);

        Assert.Equal(0, status.Used);
        Assert.Equal(2, status.Remaining);
    }

    [Fact]
    public async Task GetMine_FiltersByStatusAndOwnershipWithPaging()
    {
        await using var host = await TestHost.CreateAsync();
        var request1 = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var request2 = await OfferTestHelpers.CreateOpenRequestAsync(
            host,
            clientId: request1.ClientId);
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request1.Seed);
        var otherNurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request1.Seed);

        await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            request1.RequestId);
        var withdrawn = await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            request2.RequestId);
        await OfferTestHelpers.SubmitAsync(
            host,
            otherNurse.UserId,
            request1.RequestId);

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<IOfferService>();
            var withdrawResult = await service.WithdrawAsync(
                nurse.UserId,
                withdrawn.Id);

            Assert.Equal("Offer withdrawn.", withdrawResult.Message);
        }

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<IOfferService>();

            var all = await service.GetMineAsync(
                nurse.UserId,
                null,
                1,
                20);

            Assert.Equal(2, all.Total);
            Assert.Equal(2, all.Items.Count);
            Assert.All(all.Items, item =>
            {
                Assert.False(string.IsNullOrWhiteSpace(item.SpecialtyNameEn));
                Assert.False(string.IsNullOrWhiteSpace(item.CityNameEn));
                Assert.Equal(ServiceType.HourlyVisit, item.ServiceType);
            });

            var active = await service.GetMineAsync(
                nurse.UserId,
                OfferStatus.Active,
                1,
                20);

            Assert.Equal(1, active.Total);
            var activeItem = Assert.Single(active.Items);
            Assert.Equal(request1.RequestId, activeItem.CareRequestId);
            Assert.Equal(OfferStatus.Active, activeItem.Status);

            var closed = await service.GetMineAsync(
                nurse.UserId,
                OfferStatus.Withdrawn,
                1,
                20);

            Assert.Equal(1, closed.Total);
            var withdrawnItem = Assert.Single(closed.Items);
            Assert.Equal(request2.RequestId, withdrawnItem.CareRequestId);
            Assert.Equal(OfferStatus.Withdrawn, withdrawnItem.Status);

            var paged = await service.GetMineAsync(
                nurse.UserId,
                null,
                1,
                1);

            Assert.Equal(2, paged.Total);
            Assert.Single(paged.Items);
            Assert.Equal(1, paged.Page);
            Assert.Equal(1, paged.PageSize);

            var other = await service.GetMineAsync(
                otherNurse.UserId,
                null,
                1,
                20);

            Assert.Equal(1, other.Total);
            Assert.Equal(
                request1.RequestId,
                Assert.Single(other.Items).CareRequestId);

            var invalid = await Assert.ThrowsAsync<BusinessException>(
                () => service.GetMineAsync(
                    nurse.UserId,
                    (OfferStatus)999,
                    1,
                    20));

            Assert.Equal("VALIDATION_ERROR", invalid.Code);
            Assert.True(invalid.Errors!.ContainsKey("status"));
        }
    }

    [Fact]
    public async Task GetForRequest_SortsByPriceRatingAndExperienceForOwnerOnly()
    {
        await using var host = await TestHost.CreateAsync();
        var request = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var nurse1 = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request.Seed);
        var nurse2 = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request.Seed);
        var nurse3 = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request.Seed);

        using (var profileScope = host.CreateScope())
        {
            var db = profileScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var profile1 = await db.NurseProfiles.SingleAsync(
                p => p.Id == nurse1.ProfileId);
            profile1.AverageRating = 4.0m;
            profile1.RatingCount = 10;
            profile1.ExperienceYears = 2;

            var profile2 = await db.NurseProfiles.SingleAsync(
                p => p.Id == nurse2.ProfileId);
            profile2.AverageRating = 5.0m;
            profile2.RatingCount = 3;
            profile2.ExperienceYears = 1;

            var profile3 = await db.NurseProfiles.SingleAsync(
                p => p.Id == nurse3.ProfileId);
            profile3.AverageRating = 3.0m;
            profile3.RatingCount = 20;
            profile3.ExperienceYears = 10;

            await db.SaveChangesAsync();
        }

        await OfferTestHelpers.SubmitAsync(
            host,
            nurse1.UserId,
            request.RequestId,
            OfferTestHelpers.DefaultOffer(300m));
        await OfferTestHelpers.SubmitAsync(
            host,
            nurse2.UserId,
            request.RequestId,
            OfferTestHelpers.DefaultOffer(500m));
        await OfferTestHelpers.SubmitAsync(
            host,
            nurse3.UserId,
            request.RequestId,
            OfferTestHelpers.DefaultOffer(400m));

        var otherClientId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IOfferService>();

        var byPrice = await service.GetForRequestAsync(
            request.ClientId,
            request.RequestId,
            null,
            1,
            20);

        Assert.Equal(3, byPrice.Total);
        Assert.Equal(
            new[] { 300m, 400m, 500m },
            byPrice.Items.Select(i => i.Price).ToArray());

        var first = byPrice.Items[0];
        Assert.Equal(PricingUnit.Visit, first.PricingUnit);
        Assert.Equal(4.0m, first.NurseAverageRating);
        Assert.Equal(10, first.NurseRatingCount);
        Assert.Equal(2, first.NurseExperienceYears);
        Assert.False(string.IsNullOrWhiteSpace(first.NurseFullName));
        Assert.False(string.IsNullOrWhiteSpace(first.SpecialtyNameEn));
        Assert.Equal(OfferStatus.Active, first.Status);

        var byRating = await service.GetForRequestAsync(
            request.ClientId,
            request.RequestId,
            OfferSort.Rating,
            1,
            20);

        Assert.Equal(
            new[] { 500m, 300m, 400m },
            byRating.Items.Select(i => i.Price).ToArray());

        var byExperience = await service.GetForRequestAsync(
            request.ClientId,
            request.RequestId,
            OfferSort.Experience,
            1,
            20);

        Assert.Equal(
            new[] { 400m, 300m, 500m },
            byExperience.Items.Select(i => i.Price).ToArray());

        var foreign = await Assert.ThrowsAsync<BusinessException>(
            () => service.GetForRequestAsync(
                otherClientId,
                request.RequestId,
                OfferSort.Price,
                1,
                20));

        Assert.Equal("REQUEST_NOT_FOUND", foreign.Code);
        Assert.Equal(404, foreign.StatusCode);

        var invalidSort = await Assert.ThrowsAsync<BusinessException>(
            () => service.GetForRequestAsync(
                request.ClientId,
                request.RequestId,
                (OfferSort)999,
                1,
                20));

        Assert.Equal("VALIDATION_ERROR", invalidSort.Code);
        Assert.True(invalidSort.Errors!.ContainsKey("sort"));
    }

    [Fact]
    public async Task Reject_OnlyOwnerCanRejectActiveOffer()
    {
        await using var host = await TestHost.CreateAsync();
        var request = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request.Seed);
        var offer = await OfferTestHelpers.SubmitAsync(
            host,
            nurse.UserId,
            request.RequestId);
        var otherClientId = await host.RegisterClientAsync(
            RequestTestHelpers.NextPhone());

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IOfferService>();

        var foreign = await Assert.ThrowsAsync<BusinessException>(
            () => service.RejectAsync(otherClientId, offer.Id));

        Assert.Equal("OFFER_NOT_FOUND", foreign.Code);
        Assert.Equal(404, foreign.StatusCode);
        Assert.Equal(
            OfferStatus.Active,
            await OfferTestHelpers.GetStatusAsync(host, offer.Id));

        var rejected = await service.RejectAsync(request.ClientId, offer.Id);

        Assert.Equal("Offer rejected.", rejected.Message);

        using var dbScope = host.CreateScope();
        var db = dbScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var entity = await db.Offers.SingleAsync(o => o.Id == offer.Id);

        Assert.Equal(OfferStatus.Rejected, entity.Status);
        Assert.NotNull(entity.UpdatedAt);

        var again = await Assert.ThrowsAsync<BusinessException>(
            () => service.RejectAsync(request.ClientId, offer.Id));

        Assert.Equal("OFFER_NOT_ACTIVE", again.Code);
        Assert.Equal(409, again.StatusCode);
    }

    [Fact]
    public async Task CancelRequest_ClosesActiveOffersOnlyOnThatRequest()
    {
        await using var host = await TestHost.CreateAsync();
        var request1 = await OfferTestHelpers.CreateOpenRequestAsync(host);
        var request2 = await OfferTestHelpers.CreateOpenRequestAsync(
            host,
            clientId: request1.ClientId);
        var nurse1 = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request1.Seed);
        var nurse2 = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            request1.Seed);

        var offer1 = await OfferTestHelpers.SubmitAsync(
            host,
            nurse1.UserId,
            request1.RequestId);
        var offer2 = await OfferTestHelpers.SubmitAsync(
            host,
            nurse2.UserId,
            request1.RequestId);
        var offer3 = await OfferTestHelpers.SubmitAsync(
            host,
            nurse1.UserId,
            request2.RequestId);

        using var scope = host.CreateScope();
        var careRequests = scope.ServiceProvider
            .GetRequiredService<ICareRequestService>();

        await careRequests.CancelAsync(request1.ClientId, request1.RequestId);

        Assert.Equal(
            OfferStatus.Closed,
            await OfferTestHelpers.GetStatusAsync(host, offer1.Id));
        Assert.Equal(
            OfferStatus.Closed,
            await OfferTestHelpers.GetStatusAsync(host, offer2.Id));
        Assert.Equal(
            OfferStatus.Active,
            await OfferTestHelpers.GetStatusAsync(host, offer3.Id));

        using var dbScope = host.CreateScope();
        var db = dbScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var closed = await db.Offers.SingleAsync(o => o.Id == offer1.Id);

        Assert.NotNull(closed.UpdatedAt);
    }

    [Fact]
    public async Task ExpireDue_ExpiresActiveOffersOnExpiredRequestOnly()
    {
        await using var host = await TestHost.CreateAsync();
        var requestDue = await OfferTestHelpers.CreateOpenRequestAsync(
            host,
            startAt: host.Clock.UtcNow.AddDays(1));
        var requestFuture = await OfferTestHelpers.CreateOpenRequestAsync(
            host,
            clientId: requestDue.ClientId,
            startAt: host.Clock.UtcNow.AddDays(3));
        var nurse1 = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            requestDue.Seed);
        var nurse2 = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            requestDue.Seed);

        var dueOffer = await OfferTestHelpers.SubmitAsync(
            host,
            nurse1.UserId,
            requestDue.RequestId);
        var futureOffer = await OfferTestHelpers.SubmitAsync(
            host,
            nurse2.UserId,
            requestFuture.RequestId);

        host.Clock.Advance(TimeSpan.FromHours(23));

        using (var scope = host.CreateScope())
        {
            var careRequests = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            var expired = await careRequests.ExpireDueAsync();

            Assert.Equal(1, expired);
        }

        Assert.Equal(
            OfferStatus.Expired,
            await OfferTestHelpers.GetStatusAsync(host, dueOffer.Id));
        Assert.Equal(
            OfferStatus.Active,
            await OfferTestHelpers.GetStatusAsync(host, futureOffer.Id));

        using var dbScope = host.CreateScope();
        var db = dbScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var dueRequest = await db.CareRequests.SingleAsync(
            r => r.Id == requestDue.RequestId);
        var futureRequest = await db.CareRequests.SingleAsync(
            r => r.Id == requestFuture.RequestId);

        Assert.Equal(RequestStatus.Expired, dueRequest.Status);
        Assert.Equal(RequestStatus.Open, futureRequest.Status);
    }
}
