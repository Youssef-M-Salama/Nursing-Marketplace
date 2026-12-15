using NursingMarketplace.Business.Dtos.Subscription;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IQuotaService
{
    Task<QuotaStatus> GetStatusAsync(
        Guid nurseProfileId,
        CancellationToken cancellationToken = default);

    Task ConsumeAsync(
        Guid nurseProfileId,
        Guid offerId,
        CancellationToken cancellationToken = default);
}
