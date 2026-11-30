using NursingMarketplace.Business.Dtos.Patient;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IPatientService
{
    Task<PatientProfileResponse> CreateAsync(
        Guid clientUserId,
        CreatePatientRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PatientProfileResponse>> GetMineAsync(
        Guid clientUserId,
        CancellationToken cancellationToken = default);

    Task<PatientProfileResponse> GetAsync(
        Guid clientUserId,
        Guid patientId,
        CancellationToken cancellationToken = default);

    Task<PatientProfileResponse> UpdateAsync(
        Guid clientUserId,
        Guid patientId,
        UpdatePatientRequest request,
        CancellationToken cancellationToken = default);

    Task ArchiveAsync(
        Guid clientUserId,
        Guid patientId,
        CancellationToken cancellationToken = default);

    Task<PatientDocumentResponse> AddDocumentAsync(
        Guid clientUserId,
        Guid patientId,
        PatientDocumentRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PatientDocumentResponse>> GetDocumentsAsync(
        Guid clientUserId,
        Guid patientId,
        CancellationToken cancellationToken = default);

    Task DeleteDocumentAsync(
        Guid clientUserId,
        Guid patientId,
        Guid documentId,
        CancellationToken cancellationToken = default);
}
