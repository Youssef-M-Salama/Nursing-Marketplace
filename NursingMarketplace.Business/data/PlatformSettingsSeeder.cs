using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Entities;

namespace NursingMarketplace.Business.Data;

/// <summary>
/// Idempotent seeder for platform settings. Missing keys are inserted with
/// their defaults; existing values are left untouched.
/// </summary>
public static class PlatformSettingsSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext db,
        IClock clock,
        CancellationToken cancellationToken = default)
    {
        var existingKeys = await db.PlatformSettings
            .Select(s => s.Key)
            .ToListAsync(cancellationToken);

        var existing = existingKeys.ToHashSet(StringComparer.Ordinal);

        var defaults = new Dictionary<string, string>
        {
            [PlatformSettingKeys.RequestExpiryHoursBeforeStart] = "2",
            [PlatformSettingKeys.QuotaTimeZone] = "Africa/Cairo",
            [PlatformSettingKeys.QuotaRefundOnWithdraw] = "false",
            [PlatformSettingKeys.BookingAutoConfirmHours] = "24",
            [PlatformSettingKeys.BookingFreeCancelHours] = "24",
            [PlatformSettingKeys.ChatReadOnlyAfterDays] = "7",
            [PlatformSettingKeys.CommissionPercent] = "0"
        };

        foreach (var (key, value) in defaults)
        {
            if (existing.Contains(key))
            {
                continue;
            }

            db.PlatformSettings.Add(new PlatformSetting
            {
                Key = key,
                Value = value,
                UpdatedAt = clock.UtcNow
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
