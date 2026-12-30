using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class SettingsService(ApplicationDbContext db)
    : ISettingsService
{
    public async Task<string?> GetValueAsync(
        string key,
        CancellationToken cancellationToken = default)
        => await db.PlatformSettings
            .AsNoTracking()
            .Where(s => s.Key == key)
            .Select(s => s.Value)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<int> GetIntAsync(
        string key,
        int defaultValue,
        CancellationToken cancellationToken = default)
    {
        var value = await GetValueAsync(key, cancellationToken);

        return int.TryParse(
            value,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out var parsed)
            ? parsed
            : defaultValue;
    }

    public async Task<bool> GetBoolAsync(
        string key,
        bool defaultValue,
        CancellationToken cancellationToken = default)
    {
        var value = await GetValueAsync(key, cancellationToken);

        return bool.TryParse(value, out var parsed)
            ? parsed
            : defaultValue;
    }

    public async Task<decimal> GetDecimalAsync(
        string key,
        decimal defaultValue,
        CancellationToken cancellationToken = default)
    {
        var value = await GetValueAsync(key, cancellationToken);

        return decimal.TryParse(
            value,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out var parsed)
            ? parsed
            : defaultValue;
    }
}
