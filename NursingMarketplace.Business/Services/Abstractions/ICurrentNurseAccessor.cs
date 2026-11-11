using NursingMarketplace.Business.Entities;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface ICurrentNurseAccessor
{
    Task<NurseProfile?> GetProfileAsync(
        CancellationToken cancellationToken = default);

    Task<NurseProfile> RequireApprovedAsync(
        CancellationToken cancellationToken = default);
}
