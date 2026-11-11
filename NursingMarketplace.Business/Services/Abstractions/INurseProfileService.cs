using NursingMarketplace.Business.Dtos.Nurse;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface INurseProfileService
{
    Task<NurseProfileResponse> CreateAsync(
        Guid userId,
        NurseProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<NurseProfileResponse> GetAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<NurseProfileResponse> UpdateAsync(
        Guid userId,
        NurseProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<NurseProfileResponse> ReplaceServicesAsync(
        Guid userId,
        IReadOnlyList<int> serviceIds,
        CancellationToken cancellationToken = default);

    Task<NurseProfileResponse> ReplaceAreasAsync(
        Guid userId,
        IReadOnlyList<int> cityIds,
        CancellationToken cancellationToken = default);

    Task<NurseProfileResponse> ReplaceRatesAsync(
        Guid userId,
        IReadOnlyList<NurseRateItem> rates,
        CancellationToken cancellationToken = default);

    Task<NurseProfileResponse> ReplaceAvailabilityAsync(
        Guid userId,
        IReadOnlyList<NurseAvailabilityItem> slots,
        CancellationToken cancellationToken = default);

    Task<NurseDocumentResponse> AddDocumentAsync(
        Guid userId,
        NurseDocumentRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NurseDocumentResponse>> GetDocumentsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task DeleteDocumentAsync(
        Guid userId,
        Guid documentId,
        CancellationToken cancellationToken = default);

    Task<NurseProfileResponse> SubmitAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
