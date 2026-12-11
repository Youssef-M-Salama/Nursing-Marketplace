using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Patient;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class CareRequestGenderRuleTests
{
    [Fact]
    public async Task FemalePatientRequest_IsVisibleOnlyToFemaleNurses()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync(RequestTestHelpers.NextPhone());
        var patient = await RequestTestHelpers.CreatePatientAsync(
            host,
            clientId,
            Gender.Female);
        var seed = await RequestTestHelpers.GetSeedShapeAsync(host);
        var start = host.Clock.UtcNow.AddDays(1);

        Guid requestId;

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            var created = await service.CreateAsync(
                clientId,
                RequestTestHelpers.CreateRequest(patient.Id, seed, start));

            requestId = created.Id;
        }

        var female = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            seed);
        var male = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Male,
            seed);

        host.CurrentUser.UserId = female.UserId;
        host.CurrentUser.Role = AppRoles.Nurse;

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            var page = await service.GetEligibleAsync(
                female.UserId,
                null,
                null,
                null,
                null,
                null,
                1,
                20);

            Assert.Contains(page.Items, r => r.Id == requestId);

            var detail = await service.GetForNurseAsync(female.UserId, requestId);

            Assert.Equal(Gender.Female, detail.PatientGender);
        }

        host.CurrentUser.UserId = male.UserId;

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            var page = await service.GetEligibleAsync(
                male.UserId,
                null,
                null,
                null,
                null,
                null,
                1,
                20);

            Assert.DoesNotContain(page.Items, r => r.Id == requestId);

            var exception = await Assert.ThrowsAsync<BusinessException>(
                () => service.GetForNurseAsync(male.UserId, requestId));

            Assert.Equal("REQUEST_NOT_FOUND", exception.Code);
            Assert.Equal(404, exception.StatusCode);
        }
    }

    [Fact]
    public async Task NurseDetail_HidesAddressAndPatientName()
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

            var created = await service.CreateAsync(
                clientId,
                RequestTestHelpers.CreateRequest(patient.Id, seed, start));

            requestId = created.Id;
        }

        var nurse = await RequestTestHelpers.CreateApprovedNurseAsync(
            host,
            Gender.Female,
            seed);

        host.CurrentUser.UserId = nurse.UserId;
        host.CurrentUser.Role = AppRoles.Nurse;

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            var detail = await service.GetForNurseAsync(nurse.UserId, requestId);
            var json = JsonSerializer.Serialize(detail);

            Assert.DoesNotContain(patient.FullName, json);
            Assert.DoesNotContain("El Nasr Street", json);
        }
    }

    [Fact]
    public async Task PatientGenderUpdate_IsBlockedWhileRequestIsOpen()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync(RequestTestHelpers.NextPhone());
        var patient = await RequestTestHelpers.CreatePatientAsync(
            host,
            clientId,
            Gender.Female);
        var seed = await RequestTestHelpers.GetSeedShapeAsync(host);

        Guid requestId;

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            var created = await service.CreateAsync(
                clientId,
                RequestTestHelpers.CreateRequest(
                    patient.Id,
                    seed,
                    host.Clock.UtcNow.AddDays(1)));

            requestId = created.Id;
        }

        var update = new UpdatePatientRequest
        {
            FullName = patient.FullName,
            Gender = Gender.Male,
            BirthDate = patient.BirthDate,
            Relation = patient.Relation,
            CareNotes = patient.CareNotes
        };

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<IPatientService>();

            var exception = await Assert.ThrowsAsync<BusinessException>(
                () => service.UpdateAsync(clientId, patient.Id, update));

            Assert.Equal("VALIDATION_ERROR", exception.Code);
            Assert.True(exception.Errors!.ContainsKey("gender"));
        }

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<ICareRequestService>();

            await service.CancelAsync(clientId, requestId);
        }

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<IPatientService>();

            var updated = await service.UpdateAsync(
                clientId,
                patient.Id,
                update);

            Assert.Equal(Gender.Male, updated.Gender);
        }
    }
}
