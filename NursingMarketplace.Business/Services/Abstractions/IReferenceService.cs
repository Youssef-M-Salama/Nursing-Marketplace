using NursingMarketplace.Business.Dtos.Reference;
using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IReferenceService
{
    Task<IReadOnlyList<GovernorateResponse>> GetGovernoratesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CityResponse>> GetCitiesAsync(
        int governorateId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SpecialtyResponse>> GetSpecialtiesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceResponse>> GetServicesAsync(
        int? specialtyId = null,
        CancellationToken cancellationToken = default);

    IReadOnlyList<ServiceType> GetServiceTypes();
}
