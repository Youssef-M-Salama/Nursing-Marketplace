using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IOtpService
{
    Task<string> CreateAsync(
        ApplicationUser user,
        OtpPurpose purpose,
        CancellationToken cancellationToken = default);

    Task<OtpCode> ValidateAsync(
        ApplicationUser user,
        OtpPurpose purpose,
        string code,
        CancellationToken cancellationToken = default);

    Task InvalidateActiveAsync(
        Guid userId,
        OtpPurpose purpose,
        CancellationToken cancellationToken = default);
}
