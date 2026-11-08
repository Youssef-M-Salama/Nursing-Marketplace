using NursingMarketplace.Business.Dtos.Account;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Common;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IAdminUserService
{
    Task<UserProfileResponse> CreateAdminAsync(
        CreateAdminRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<AdminUserListItemResponse>> GetUsersAsync(
        AdminUserQuery query,
        CancellationToken cancellationToken = default);

    Task<UserProfileResponse> GetUserAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<UserProfileResponse> SetUserActiveAsync(
        Guid id,
        bool isActive,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
