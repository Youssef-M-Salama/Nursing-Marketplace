using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Account;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IAdminUserService
{
    Task<UserProfileResponse> CreateAdminAsync(
        CreateAdminRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
