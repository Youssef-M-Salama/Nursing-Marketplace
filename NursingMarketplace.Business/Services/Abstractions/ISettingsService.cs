namespace NursingMarketplace.Business.Services.Abstractions;

public interface ISettingsService
{
    Task<string?> GetValueAsync(
        string key,
        CancellationToken cancellationToken = default);

    Task<int> GetIntAsync(
        string key,
        int defaultValue,
        CancellationToken cancellationToken = default);

    Task<bool> GetBoolAsync(
        string key,
        bool defaultValue,
        CancellationToken cancellationToken = default);
}
