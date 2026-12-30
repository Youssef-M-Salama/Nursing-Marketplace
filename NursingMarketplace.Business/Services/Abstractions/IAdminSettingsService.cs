using NursingMarketplace.Business.Dtos.Admin;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IAdminSettingsService
{
    Task<AdminSettingsResponse> GetAsync(
        CancellationToken cancellationToken = default);

    Task<AdminSettingsResponse> UpdateAsync(
        UpdateAdminSettingsRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
