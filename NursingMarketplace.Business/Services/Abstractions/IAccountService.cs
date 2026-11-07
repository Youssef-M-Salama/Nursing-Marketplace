using NursingMarketplace.Business.Dtos.Account;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IAccountService
{
    Task<UserProfileResponse> GetMeAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<UserProfileResponse> UpdateMeAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default);

    Task DeactivateAsync(
        Guid userId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
