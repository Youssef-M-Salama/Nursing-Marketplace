using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Common;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface INurseVerificationService
{
    Task<PagedResponse<AdminNurseListItemResponse>> GetNursesAsync(
        AdminNurseQuery query,
        CancellationToken cancellationToken = default);

    Task<AdminNurseDetailResponse> GetNurseAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<AdminNurseDetailResponse> StartReviewAsync(
        Guid id,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<AdminNurseDetailResponse> ApproveAsync(
        Guid id,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<AdminNurseDetailResponse> RejectAsync(
        Guid id,
        string reason,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<AdminNurseDetailResponse> SuspendAsync(
        Guid id,
        string reason,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<AdminNurseDetailResponse> UnsuspendAsync(
        Guid id,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
