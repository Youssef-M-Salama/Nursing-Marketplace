using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Dtos.Patient;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

internal static class PatientTestHelpers
{
    public static CreatePatientRequest DefaultCreateRequest(
        bool consentGiven = true,
        string? careNotes = "Needs help with mobility.")
        => new()
        {
            FullName = "Sara Ahmed",
            Gender = Gender.Female,
            Relation = PatientRelation.Parent,
            BirthDate = new DateOnly(1958, 2, 14),
            CareNotes = careNotes,
            ConsentGiven = consentGiven
        };

    public static async Task<PatientProfileResponse> CreatePatientAsync(
        TestHost host,
        Guid clientUserId,
        CreatePatientRequest? request = null)
    {
        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPatientService>();

        return await service.CreateAsync(
            clientUserId,
            request ?? DefaultCreateRequest());
    }

    public static Task<Guid> UploadMedicalFileAsync(
        TestHost host,
        Guid ownerUserId)
        => NurseTestHelpers.UploadFileAsync(
            host,
            ownerUserId,
            FilePurpose.MedicalDocument);
}
