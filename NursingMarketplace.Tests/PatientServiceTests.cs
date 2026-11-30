using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Patient;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class PatientServiceTests
{
    [Fact]
    public async Task CreatePatient_ReturnsFieldsAndRecordsConsent()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync();

        var patient = await PatientTestHelpers.CreatePatientAsync(host, clientId);

        Assert.Equal(clientId, patient.ClientUserId);
        Assert.Equal("Sara Ahmed", patient.FullName);
        Assert.Equal(Gender.Female, patient.Gender);
        Assert.Equal(PatientRelation.Parent, patient.Relation);
        Assert.Equal("Needs help with mobility.", patient.CareNotes);
        Assert.True(patient.ConsentGiven);
        Assert.False(patient.IsArchived);
        Assert.Equal(host.Clock.UtcNow, patient.ConsentAt);
    }

    [Fact]
    public async Task CreatePatient_RequiresGender()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync();

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPatientService>();

        var request = PatientTestHelpers.DefaultCreateRequest();
        request.Gender = null;

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.CreateAsync(clientId, request));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Contains("gender", exception.Errors!.Keys);
    }

    [Fact]
    public async Task CreatePatient_RequiresConsent()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync();

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPatientService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.CreateAsync(
                clientId,
                PatientTestHelpers.DefaultCreateRequest(consentGiven: false)));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Contains("consentGiven", exception.Errors!.Keys);
    }

    [Fact]
    public async Task CreatePatient_AggregatesValidationErrors()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync();

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPatientService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.CreateAsync(
                clientId,
                new CreatePatientRequest
                {
                    FullName = " ",
                    Gender = null,
                    Relation = default,
                    BirthDate = DateOnly.FromDateTime(host.Clock.UtcNow).AddDays(1),
                    CareNotes = new string('x', 2001),
                    ConsentGiven = false
                }));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Contains("fullName", exception.Errors!.Keys);
        Assert.Contains("gender", exception.Errors.Keys);
        Assert.Contains("relation", exception.Errors.Keys);
        Assert.Contains("birthDate", exception.Errors.Keys);
        Assert.Contains("careNotes", exception.Errors.Keys);
        Assert.Contains("consentGiven", exception.Errors.Keys);
    }

    [Fact]
    public async Task Client_CannotReadAnotherClientsPatient()
    {
        await using var host = await TestHost.CreateAsync();
        var ownerId = await host.RegisterClientAsync("01000000011");
        var otherId = await host.RegisterClientAsync("01000000022");

        var patient = await PatientTestHelpers.CreatePatientAsync(host, ownerId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPatientService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.GetAsync(otherId, patient.Id));

        Assert.Equal("PATIENT_PROFILE_NOT_FOUND", exception.Code);
        Assert.Equal(404, exception.StatusCode);
    }

    [Fact]
    public async Task GetMine_ReturnsOnlyOwnActivePatients()
    {
        await using var host = await TestHost.CreateAsync();
        var ownerId = await host.RegisterClientAsync("01000000011");
        var otherId = await host.RegisterClientAsync("01000000022");

        var archived = await PatientTestHelpers.CreatePatientAsync(host, ownerId);
        await PatientTestHelpers.CreatePatientAsync(host, ownerId);
        await PatientTestHelpers.CreatePatientAsync(host, otherId);

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IPatientService>();
            await service.ArchiveAsync(ownerId, archived.Id);
        }

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IPatientService>();
            var patients = await service.GetMineAsync(ownerId);

            Assert.Single(patients);
            Assert.All(patients, p => Assert.Equal(ownerId, p.ClientUserId));
            Assert.DoesNotContain(patients, p => p.Id == archived.Id);
        }
    }

    [Fact]
    public async Task ArchivePatient_HidesItFromDetail()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync();
        var patient = await PatientTestHelpers.CreatePatientAsync(host, clientId);

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IPatientService>();
            await service.ArchiveAsync(clientId, patient.Id);
        }

        using (var scope = host.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IPatientService>();

            var exception = await Assert.ThrowsAsync<BusinessException>(
                () => service.GetAsync(clientId, patient.Id));

            Assert.Equal("PATIENT_PROFILE_NOT_FOUND", exception.Code);
        }
    }

    [Fact]
    public async Task UpdatePatient_UpdatesEditableFields()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync();
        var patient = await PatientTestHelpers.CreatePatientAsync(host, clientId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPatientService>();

        var updated = await service.UpdateAsync(
            clientId,
            patient.Id,
            new UpdatePatientRequest
            {
                FullName = "Sara Ali",
                Gender = Gender.Female,
                Relation = PatientRelation.Relative,
                CareNotes = "Updated notes."
            });

        Assert.Equal("Sara Ali", updated.FullName);
        Assert.Equal(PatientRelation.Relative, updated.Relation);
        Assert.Equal("Updated notes.", updated.CareNotes);
        Assert.NotNull(updated.UpdatedAt);
    }

    [Fact]
    public async Task CareNotes_AreEncryptedAtRest()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync();
        const string notes = "Confidential care notes.";

        var patient = await PatientTestHelpers.CreatePatientAsync(
            host,
            clientId,
            PatientTestHelpers.DefaultCreateRequest(careNotes: notes));

        using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var stored = await db.Database
            .SqlQueryRaw<string>(
                "SELECT \"CareNotes\" AS \"Value\" FROM \"PatientProfiles\" WHERE \"Id\" = {0}",
                patient.Id)
            .SingleAsync();

        Assert.NotEqual(notes, stored);
        Assert.DoesNotContain(notes, stored);
    }

    [Fact]
    public async Task AddDocument_AttachesOwnedMedicalFile()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync();
        var patient = await PatientTestHelpers.CreatePatientAsync(host, clientId);
        var fileId = await PatientTestHelpers.UploadMedicalFileAsync(host, clientId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPatientService>();

        var document = await service.AddDocumentAsync(
            clientId,
            patient.Id,
            new PatientDocumentRequest
            {
                FileId = fileId,
                Title = "Blood test"
            });

        Assert.Equal(patient.Id, document.PatientProfileId);
        Assert.Equal(fileId, document.FileId);
        Assert.Equal("Blood test", document.Title);
        Assert.Equal("document.png", document.FileName);

        var documents = await service.GetDocumentsAsync(clientId, patient.Id);
        Assert.Single(documents);
    }

    [Fact]
    public async Task AddDocument_RejectsFileWithWrongPurpose()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync();
        var patient = await PatientTestHelpers.CreatePatientAsync(host, clientId);
        var fileId = await NurseTestHelpers.UploadFileAsync(
            host,
            clientId,
            FilePurpose.NurseDocument);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPatientService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.AddDocumentAsync(
                clientId,
                patient.Id,
                new PatientDocumentRequest { FileId = fileId }));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Contains("fileId", exception.Errors!.Keys);
    }

    [Fact]
    public async Task DeleteDocument_RemovesDocument()
    {
        await using var host = await TestHost.CreateAsync();
        var clientId = await host.RegisterClientAsync();
        var patient = await PatientTestHelpers.CreatePatientAsync(host, clientId);
        var fileId = await PatientTestHelpers.UploadMedicalFileAsync(host, clientId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPatientService>();

        var document = await service.AddDocumentAsync(
            clientId,
            patient.Id,
            new PatientDocumentRequest { FileId = fileId });

        await service.DeleteDocumentAsync(clientId, patient.Id, document.Id);

        var documents = await service.GetDocumentsAsync(clientId, patient.Id);
        Assert.Empty(documents);
    }
}
