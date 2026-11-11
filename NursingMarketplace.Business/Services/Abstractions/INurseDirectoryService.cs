using NursingMarketplace.Business.Dtos.Nurse;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface INurseDirectoryService
{
    Task<PublicNurseProfileResponse> GetPublicProfileAsync(
        Guid nurseProfileId,
        CancellationToken cancellationToken = default);
}
