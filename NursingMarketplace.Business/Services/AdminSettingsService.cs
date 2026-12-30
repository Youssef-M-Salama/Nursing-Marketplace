using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class AdminSettingsService(
    ApplicationDbContext db,
    ISettingsService settings,
    IAuditService auditService,
    IClock clock) : IAdminSettingsService
{
    private const decimal DefaultCommissionPercent = 0m;
    private const int DefaultRequestExpiryHoursBeforeStart = 2;
    private const int DefaultBookingAutoConfirmHours = 24;
    private const int DefaultBookingFreeCancelHours = 24;
    private const int DefaultChatReadOnlyAfterDays = 7;
    private const string DefaultQuotaTimeZone = "Africa/Cairo";
    private const bool DefaultQuotaRefundOnWithdraw = false;

    public async Task<AdminSettingsResponse> GetAsync(
        CancellationToken cancellationToken = default)
        => new()
        {
            CommissionPercent = await settings.GetDecimalAsync(
                PlatformSettingKeys.CommissionPercent,
                DefaultCommissionPercent,
                cancellationToken),
            RequestExpiryHoursBeforeStart = await settings.GetIntAsync(
                PlatformSettingKeys.RequestExpiryHoursBeforeStart,
                DefaultRequestExpiryHoursBeforeStart,
                cancellationToken),
            BookingAutoConfirmHours = await settings.GetIntAsync(
                PlatformSettingKeys.BookingAutoConfirmHours,
                DefaultBookingAutoConfirmHours,
                cancellationToken),
            BookingFreeCancelHours = await settings.GetIntAsync(
                PlatformSettingKeys.BookingFreeCancelHours,
                DefaultBookingFreeCancelHours,
                cancellationToken),
            ChatReadOnlyAfterDays = await settings.GetIntAsync(
                PlatformSettingKeys.ChatReadOnlyAfterDays,
                DefaultChatReadOnlyAfterDays,
                cancellationToken),
            QuotaTimeZone = await settings.GetValueAsync(
                PlatformSettingKeys.QuotaTimeZone,
                cancellationToken)
                ?? DefaultQuotaTimeZone,
            QuotaRefundOnWithdraw = await settings.GetBoolAsync(
                PlatformSettingKeys.QuotaRefundOnWithdraw,
                DefaultQuotaRefundOnWithdraw,
                cancellationToken)
        };

    public async Task<AdminSettingsResponse> UpdateAsync(
        UpdateAdminSettingsRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var updates = ValidateAndCollect(request);

        if (updates.Count == 0)
        {
            return await GetAsync(cancellationToken);
        }

        var now = clock.UtcNow;

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        var keys = updates.Keys.ToList();

        var existing = await db.PlatformSettings
            .Where(s => keys.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, StringComparer.Ordinal, cancellationToken);

        foreach (var (key, value) in updates)
        {
            if (existing.TryGetValue(key, out var setting))
            {
                setting.Value = value;
                setting.UpdatedAt = now;
            }
            else
            {
                db.PlatformSettings.Add(new PlatformSetting
                {
                    Key = key,
                    Value = value,
                    UpdatedAt = now
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.SettingsUpdated",
            nameof(PlatformSetting),
            null,
            new { Keys = updates.Keys.OrderBy(k => k).ToArray() },
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return await GetAsync(cancellationToken);
    }

    private static Dictionary<string, string> ValidateAndCollect(
        UpdateAdminSettingsRequest request)
    {
        var errors = new ValidationCollector();
        var updates = new Dictionary<string, string>(StringComparer.Ordinal);

        if (request.CommissionPercent is { } commission)
        {
            var rounded = Money.Round(commission);

            if (rounded < 0m || rounded > 100m)
            {
                errors.Add(
                    "commissionPercent",
                    "Commission percent must be between 0 and 100.");
            }

            updates[PlatformSettingKeys.CommissionPercent] =
                rounded.ToString(CultureInfo.InvariantCulture);
        }

        if (request.RequestExpiryHoursBeforeStart is { } expiry)
        {
            if (expiry < 0)
            {
                errors.Add(
                    "requestExpiryHoursBeforeStart",
                    "Expiry hours must be zero or greater.");
            }

            updates[PlatformSettingKeys.RequestExpiryHoursBeforeStart] =
                expiry.ToString(CultureInfo.InvariantCulture);
        }

        if (request.BookingAutoConfirmHours is { } autoConfirm)
        {
            if (autoConfirm <= 0)
            {
                errors.Add(
                    "bookingAutoConfirmHours",
                    "Auto-confirm hours must be greater than zero.");
            }

            updates[PlatformSettingKeys.BookingAutoConfirmHours] =
                autoConfirm.ToString(CultureInfo.InvariantCulture);
        }

        if (request.BookingFreeCancelHours is { } freeCancel)
        {
            if (freeCancel < 0)
            {
                errors.Add(
                    "bookingFreeCancelHours",
                    "Free cancellation hours must be zero or greater.");
            }

            updates[PlatformSettingKeys.BookingFreeCancelHours] =
                freeCancel.ToString(CultureInfo.InvariantCulture);
        }

        if (request.ChatReadOnlyAfterDays is { } readOnly)
        {
            if (readOnly <= 0)
            {
                errors.Add(
                    "chatReadOnlyAfterDays",
                    "Read-only days must be greater than zero.");
            }

            updates[PlatformSettingKeys.ChatReadOnlyAfterDays] =
                readOnly.ToString(CultureInfo.InvariantCulture);
        }

        if (request.QuotaTimeZone is not null)
        {
            var timeZone = request.QuotaTimeZone.Trim();

            if (string.IsNullOrWhiteSpace(timeZone))
            {
                errors.Add("quotaTimeZone", "Time zone is required.");
            }
            else if (timeZone.Length > 100)
            {
                errors.Add(
                    "quotaTimeZone",
                    "Time zone must not exceed 100 characters.");
            }
            else
            {
                try
                {
                    TimeZoneInfo.FindSystemTimeZoneById(timeZone);
                }
                catch (Exception ex) when (
                    ex is TimeZoneNotFoundException
                        or InvalidTimeZoneException)
                {
                    errors.Add("quotaTimeZone", "Time zone is invalid.");
                }
            }

            updates[PlatformSettingKeys.QuotaTimeZone] = timeZone;
        }

        if (request.QuotaRefundOnWithdraw is { } refundOnWithdraw)
        {
            updates[PlatformSettingKeys.QuotaRefundOnWithdraw] =
                refundOnWithdraw ? "true" : "false";
        }

        errors.ThrowIfAny();

        return updates;
    }
}
