namespace NursingMarketplace.Business.Services.Abstractions;

public interface INewRequestNotifierService
{
    Task<int> NotifyPendingAsync(
        CancellationToken cancellationToken = default);
}
