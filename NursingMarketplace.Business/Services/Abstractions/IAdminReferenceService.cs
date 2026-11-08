using NursingMarketplace.Business.Dtos.Admin;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IAdminReferenceService
{
    Task<IReadOnlyList<AdminGovernorateResponse>> GetGovernoratesAsync(
        CancellationToken cancellationToken = default);

    Task<AdminGovernorateResponse> SetGovernorateActiveAsync(
        int id,
        bool isActive,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminCityResponse>> GetCitiesAsync(
        int? governorateId,
        CancellationToken cancellationToken = default);

    Task<AdminCityResponse> SetCityActiveAsync(
        int id,
        bool isActive,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminSpecialtyResponse>> GetSpecialtiesAsync(
        CancellationToken cancellationToken = default);

    Task<AdminSpecialtyResponse> CreateSpecialtyAsync(
        SpecialtyRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<AdminSpecialtyResponse> UpdateSpecialtyAsync(
        int id,
        SpecialtyRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<AdminSpecialtyResponse> SetSpecialtyActiveAsync(
        int id,
        bool isActive,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminServiceResponse>> GetServicesAsync(
        CancellationToken cancellationToken = default);

    Task<AdminServiceResponse> CreateServiceAsync(
        ServiceRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<AdminServiceResponse> UpdateServiceAsync(
        int id,
        ServiceRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<AdminServiceResponse> SetServiceActiveAsync(
        int id,
        bool isActive,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
