using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Nurse;
using NursingMarketplace.Business.Dtos.Request;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class CareRequestServiceTests
{
    [Fact]
    public async Task Create_CopiesPatientGenderAndComputesExpiry()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync(RequestTestHelpers.NextPhone());
        var patient = await RequestTestHelpers.CreatePatientAsync(
            host,
            clientId,
            Gender.Female);
        var seed = await RequestTestHelpers.GetSeedShapeAsync(host);
        var start = host.Clock.UtcNow.AddDays(1);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ICareRequestService>();

        var created = await service.CreateAsync(
            clientId,
            RequestTestHelpers.CreateRequest(patient.Id, seed, start));

        Assert.Equal(patient.Id, created.PatientProfileId);
        Assert.Equal(patient.FullName, created.PatientFullName);
        Assert.Equal(Gender.Female, created.PatientGender);
        Assert.Equal(RequestStatus.Open, created.Status);
        Assert.Equal(start.AddHours(-2), created.ExpiresAt);
        Assert.Equal("12 El Nasr Street, Apt 4", created.AddressLine);
    }

    [Fact]
    public async Task Create_AggregatesValidationErrors()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync(RequestTestHelpers.NextPhone());
        var patient = await RequestTestHelpers.CreatePatientAsync(host, clientId);
        var seed = await RequestTestHelpers.GetSeedShapeAsync(host);

        var start = host.Clock.UtcNow;
        var request = RequestTestHelpers.CreateRequest(patient.Id, seed, start);
        request.ServiceType = null;
        request.SpecialtyId = 0;
        request.GovernorateId = 0;
        request.CityId = 0;
        request.AddressLine = "  ";
        request.Budget = -1;
        request.Latitude = 100;
        request.Longitude = -200;
        request.EndAt = start.AddHours(-1);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ICareRequestService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.CreateAsync(clientId, request));

        Assert.Equal("VALIDATION_ERROR", exception.Code);

        var errors = exception.Errors!;
        Assert.True(errors.ContainsKey("serviceType"));
        Assert.True(errors.ContainsKey("specialtyId"));
        Assert.True(errors.ContainsKey("governorateId"));
        Assert.True(errors.ContainsKey("cityId"));
        Assert.True(errors.ContainsKey("addressLine"));
        Assert.True(errors.ContainsKey("budget"));
        Assert.True(errors.ContainsKey("latitude"));
        Assert.True(errors.ContainsKey("longitude"));
        Assert.True(errors.ContainsKey("startAt"));
        Assert.True(errors.ContainsKey("endAt"));
    }

    [Fact]
    public async Task UpdateAndCancel_AreBlockedWhenRequestIsNotOpen()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync(RequestTestHelpers.NextPhone());
        var patient = await RequestTestHelpers.CreatePatientAsync(host, clientId);
        var seed = await RequestTestHelpers.GetSeedShapeAsync(host);
        var request = RequestTestHelpers.CreateRequest(
            patient.Id,
            seed,
            host.Clock.UtcNow.AddDays(1));

        Guid requestId;

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            requestId = (await service.CreateAsync(clientId, request)).Id;
        }

        using (var scope = host.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var entity = await db.CareRequests.SingleAsync(r => r.Id == requestId);
            entity.Status = RequestStatus.Booked;
            await db.SaveChangesAsync();
        }

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            var updateException = await Assert.ThrowsAsync<BusinessException>(
                () => service.UpdateAsync(
                    clientId,
                    requestId,
                    RequestTestHelpers.ToUpdateRequest(request)));

            Assert.Equal("REQUEST_NOT_OPEN", updateException.Code);
            Assert.Equal(409, updateException.StatusCode);

            var cancelException = await Assert.ThrowsAsync<BusinessException>(
                () => service.CancelAsync(clientId, requestId));

            Assert.Equal("REQUEST_NOT_OPEN", cancelException.Code);
        }
    }

    [Fact]
    public async Task Cancel_SetsCancelledStatus()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync(RequestTestHelpers.NextPhone());
        var patient = await RequestTestHelpers.CreatePatientAsync(host, clientId);
        var seed = await RequestTestHelpers.GetSeedShapeAsync(host);
        var request = RequestTestHelpers.CreateRequest(
            patient.Id,
            seed,
            host.Clock.UtcNow.AddDays(1));

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ICareRequestService>();

        var created = await service.CreateAsync(clientId, request);
        var result = await service.CancelAsync(clientId, created.Id);
        var cancelled = await service.GetAsync(clientId, created.Id);

        Assert.Equal("Care request cancelled.", result.Message);
        Assert.Equal(RequestStatus.Cancelled, cancelled.Status);
        Assert.NotNull(cancelled.UpdatedAt);
    }

    [Fact]
    public async Task ExpireDue_ExpiresOnlyPastRequests()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync(RequestTestHelpers.NextPhone());
        var patient = await RequestTestHelpers.CreatePatientAsync(host, clientId);
        var seed = await RequestTestHelpers.GetSeedShapeAsync(host);

        Guid dueId;
        Guid futureId;

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            var due = await service.CreateAsync(
                clientId,
                RequestTestHelpers.CreateRequest(
                    patient.Id,
                    seed,
                    host.Clock.UtcNow.AddDays(1)));

            var future = await service.CreateAsync(
                clientId,
                RequestTestHelpers.CreateRequest(
                    patient.Id,
                    seed,
                    host.Clock.UtcNow.AddDays(3)));

            dueId = due.Id;
            futureId = future.Id;
        }

        host.Clock.Advance(TimeSpan.FromHours(23));

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            var expired = await service.ExpireDueAsync();

            Assert.Equal(1, expired);
        }

        using (var scope = host.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            Assert.Equal(
                RequestStatus.Expired,
                (await db.CareRequests.SingleAsync(r => r.Id == dueId)).Status);

            Assert.Equal(
                RequestStatus.Open,
                (await db.CareRequests.SingleAsync(r => r.Id == futureId)).Status);
        }
    }

    [Fact]
    public async Task GetMine_FiltersByStatus()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync(RequestTestHelpers.NextPhone());
        var patient = await RequestTestHelpers.CreatePatientAsync(host, clientId);
        var seed = await RequestTestHelpers.GetSeedShapeAsync(host);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ICareRequestService>();

        var first = await service.CreateAsync(
            clientId,
            RequestTestHelpers.CreateRequest(
                patient.Id,
                seed,
                host.Clock.UtcNow.AddDays(1)));

        await service.CreateAsync(
            clientId,
            RequestTestHelpers.CreateRequest(
                patient.Id,
                seed,
                host.Clock.UtcNow.AddDays(2)));

        await service.CancelAsync(clientId, first.Id);

        var open = await service.GetMineAsync(clientId, RequestStatus.Open, 1, 20);
        var cancelled = await service.GetMineAsync(
            clientId,
            RequestStatus.Cancelled,
            1,
            20);
        var all = await service.GetMineAsync(clientId, null, 1, 20);

        Assert.Equal(1, open.Total);
        Assert.Equal(1, cancelled.Total);
        Assert.Equal(2, all.Total);
    }

    [Fact]
    public async Task AddDocument_RequiresOwnedRequestDocumentFile()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync(RequestTestHelpers.NextPhone());
        var patient = await RequestTestHelpers.CreatePatientAsync(host, clientId);
        var seed = await RequestTestHelpers.GetSeedShapeAsync(host);
        var fileId = await NurseTestHelpers.UploadFileAsync(
            host,
            clientId,
            FilePurpose.RequestDocument);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ICareRequestService>();

        var created = await service.CreateAsync(
            clientId,
            RequestTestHelpers.CreateRequest(
                patient.Id,
                seed,
                host.Clock.UtcNow.AddDays(1)));

        var document = await service.AddDocumentAsync(
            clientId,
            created.Id,
            new CareRequestDocumentRequest { FileId = fileId });

        Assert.Equal(created.Id, document.RequestId);
        Assert.Equal(fileId, document.FileId);
        Assert.Equal("document.png", document.FileName);

        var duplicate = await Assert.ThrowsAsync<BusinessException>(
            () => service.AddDocumentAsync(
                clientId,
                created.Id,
                new CareRequestDocumentRequest { FileId = fileId }));

        Assert.Equal("VALIDATION_ERROR", duplicate.Code);
        Assert.True(duplicate.Errors!.ContainsKey("fileId"));
    }

    [Fact]
    public async Task AddDocument_RejectsFileWithWrongPurpose()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync(RequestTestHelpers.NextPhone());
        var patient = await RequestTestHelpers.CreatePatientAsync(host, clientId);
        var seed = await RequestTestHelpers.GetSeedShapeAsync(host);
        var wrongFileId = await NurseTestHelpers.UploadFileAsync(
            host,
            clientId,
            FilePurpose.MedicalDocument);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ICareRequestService>();

        var created = await service.CreateAsync(
            clientId,
            RequestTestHelpers.CreateRequest(
                patient.Id,
                seed,
                host.Clock.UtcNow.AddDays(1)));

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.AddDocumentAsync(
                clientId,
                created.Id,
                new CareRequestDocumentRequest { FileId = wrongFileId }));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.True(exception.Errors!.ContainsKey("fileId"));
    }

    [Fact]
    public async Task GetEligible_FiltersByAvailabilityAndArea()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync(RequestTestHelpers.NextPhone());
        var patient = await RequestTestHelpers.CreatePatientAsync(host, clientId);
        var seed = await RequestTestHelpers.GetSeedShapeAsync(host);
        var start = host.Clock.UtcNow.AddDays(1);

        Guid requestId;

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            requestId = (await service.CreateAsync(
                clientId,
                RequestTestHelpers.CreateRequest(patient.Id, seed, start))).Id;
        }

        var unavailable = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            seed);

        var startTime = TimeOnly.FromDateTime(start);
        var slot = startTime.Hour < 12
            ? (Start: new TimeOnly(20, 0), End: new TimeOnly(23, 0))
            : (Start: new TimeOnly(1, 0), End: new TimeOnly(6, 0));

        using (var scope = host.CreateScope())
        {
            var profileService = scope.ServiceProvider
                .GetRequiredService<INurseProfileService>();

            await profileService.ReplaceAvailabilityAsync(
                unavailable.UserId,
                new[]
                {
                    new NurseAvailabilityItem
                    {
                        DayOfWeek = (int)start.DayOfWeek,
                        StartTime = slot.Start,
                        EndTime = slot.End
                    }
                });
        }

        RequestTestHelpers.SeedShape otherSeed;

        using (var scope = host.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var alt = await db.Cities
                .Where(c => c.GovernorateId != seed.GovernorateId)
                .Select(c => new { c.Id, c.GovernorateId })
                .FirstAsync();

            otherSeed = new RequestTestHelpers.SeedShape(
                seed.SpecialtyId,
                seed.ServiceId,
                alt.GovernorateId,
                alt.Id);
        }

        var otherArea = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            otherSeed);

        host.CurrentUser.Role = AppRoles.Nurse;

        foreach (var nurse in new[] { unavailable, otherArea })
        {
            host.CurrentUser.UserId = nurse.UserId;

            using var scope = host.CreateScope();
            var service = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            var page = await service.GetEligibleAsync(
                nurse.UserId,
                null,
                null,
                null,
                null,
                null,
                1,
                20);

            Assert.DoesNotContain(page.Items, r => r.Id == requestId);

            var exception = await Assert.ThrowsAsync<BusinessException>(
                () => service.GetForNurseAsync(nurse.UserId, requestId));

            Assert.Equal("REQUEST_NOT_FOUND", exception.Code);
        }
    }
}
