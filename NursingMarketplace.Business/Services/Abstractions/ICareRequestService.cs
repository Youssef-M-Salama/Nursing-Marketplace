using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Request;
using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface ICareRequestService
{
    Task<CareRequestResponse> CreateAsync(
        Guid clientUserId,
        CreateCareRequestRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<CareRequestSummaryResponse>> GetMineAsync(
        Guid clientUserId,
        RequestStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<CareRequestResponse> GetAsync(
        Guid clientUserId,
        Guid requestId,
        CancellationToken cancellationToken = default);

    Task<CareRequestResponse> UpdateAsync(
        Guid clientUserId,
        Guid requestId,
        UpdateCareRequestRequest request,
        CancellationToken cancellationToken = default);

    Task<MessageResponse> CancelAsync(
        Guid clientUserId,
        Guid requestId,
        CancellationToken cancellationToken = default);

    Task<CareRequestDocumentResponse> AddDocumentAsync(
        Guid clientUserId,
        Guid requestId,
        CareRequestDocumentRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<NurseCareRequestSummaryResponse>> GetEligibleAsync(
        Guid userId,
        int? governorateId,
        ServiceType? serviceType,
        int? specialtyId,
        DateTime? from,
        DateTime? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<NurseCareRequestDetailResponse> GetForNurseAsync(
        Guid userId,
        Guid requestId,
        CancellationToken cancellationToken = default);

    Task<int> ExpireDueAsync(
        CancellationToken cancellationToken = default);
}
