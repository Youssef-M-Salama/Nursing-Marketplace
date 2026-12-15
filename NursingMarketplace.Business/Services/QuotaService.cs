using System.Collections.Concurrent;
using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Subscription;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class QuotaService(
    ApplicationDbContext db,
    IClock clock,
    ISettingsService settings,
    ISubscriptionService subscriptions) : IQuotaService
{
    private const string PerSubscriptionKey = "sub";

    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> Gates = new();

    public async Task<QuotaStatus> GetStatusAsync(
        Guid nurseProfileId,
        CancellationToken cancellationToken = default)
    {
        var effective = await subscriptions.ResolveEffectiveAsync(
            nurseProfileId,
            createFreeIfMissing: false,
            cancellationToken);

        var now = clock.UtcNow;
        var periodKey = await ComputePeriodKeyAsync(
            effective.QuotaPeriod,
            now,
            cancellationToken);

        var used = await CountAsync(effective, periodKey, cancellationToken);

        int? limit = effective.IsUnlimited ? null : effective.OfferQuota ?? 0;
        int? remaining = limit is { } value ? Math.Max(0, value - used) : null;

        var resetsAt = effective.QuotaPeriod == QuotaPeriod.Daily
            ? await ComputeNextMidnightUtcAsync(now, cancellationToken)
            : effective.EndsAt;

        return new QuotaStatus
        {
            PlanName = effective.PlanName,
            Used = used,
            Limit = limit,
            Remaining = remaining,
            IsUnlimited = effective.IsUnlimited,
            Period = effective.QuotaPeriod,
            ResetsAt = resetsAt
        };
    }

    public async Task ConsumeAsync(
        Guid nurseProfileId,
        Guid offerId,
        CancellationToken cancellationToken = default)
    {
        var gate = Gates.GetOrAdd(
            nurseProfileId,
            _ => new SemaphoreSlim(1, 1));

        await gate.WaitAsync(cancellationToken);

        try
        {
            var ownsTransaction = db.Database.CurrentTransaction is null;

            await using var transaction = ownsTransaction
                ? await db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken)
                : null;

            var effective = await subscriptions.ResolveEffectiveAsync(
                nurseProfileId,
                createFreeIfMissing: true,
                cancellationToken);

            var now = clock.UtcNow;
            var periodKey = await ComputePeriodKeyAsync(
                effective.QuotaPeriod,
                now,
                cancellationToken);

            if (!effective.IsUnlimited)
            {
                var limit = effective.OfferQuota ?? 0;
                var used = await CountAsync(
                    effective,
                    periodKey,
                    cancellationToken);

                if (used >= limit)
                {
                    throw BusinessException.Conflict(
                        "QUOTA_EXCEEDED",
                        "The offer quota for the current period has been reached.");
                }
            }

            db.OfferUsages.Add(new OfferUsage
            {
                NurseSubscriptionId = effective.SubscriptionId,
                NurseProfileId = nurseProfileId,
                OfferId = offerId,
                PeriodKey = periodKey,
                UsedAt = now
            });

            await db.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private Task<int> CountAsync(
        EffectiveSubscription effective,
        string periodKey,
        CancellationToken cancellationToken)
    {
        if (effective.QuotaPeriod == QuotaPeriod.Daily)
        {
            return db.OfferUsages.CountAsync(
                u => u.NurseProfileId == effective.NurseProfileId
                    && u.PeriodKey == periodKey,
                cancellationToken);
        }

        if (effective.SubscriptionId == Guid.Empty)
        {
            return Task.FromResult(0);
        }

        return db.OfferUsages.CountAsync(
            u => u.NurseSubscriptionId == effective.SubscriptionId
                && u.PeriodKey == PerSubscriptionKey,
            cancellationToken);
    }

    private async Task<string> ComputePeriodKeyAsync(
        QuotaPeriod period,
        DateTime now,
        CancellationToken cancellationToken)
    {
        if (period == QuotaPeriod.PerSubscription)
        {
            return PerSubscriptionKey;
        }

        var timeZone = await GetTimeZoneAsync(cancellationToken);
        var local = TimeZoneInfo.ConvertTimeFromUtc(now, timeZone);

        return local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private async Task<DateTime> ComputeNextMidnightUtcAsync(
        DateTime now,
        CancellationToken cancellationToken)
    {
        var timeZone = await GetTimeZoneAsync(cancellationToken);
        var local = TimeZoneInfo.ConvertTimeFromUtc(now, timeZone);
        var nextLocalMidnight = DateTime.SpecifyKind(
            local.Date.AddDays(1),
            DateTimeKind.Unspecified);

        return TimeZoneInfo.ConvertTimeToUtc(nextLocalMidnight, timeZone);
    }

    private async Task<TimeZoneInfo> GetTimeZoneAsync(
        CancellationToken cancellationToken)
    {
        var id = await settings.GetValueAsync(
            PlatformSettingKeys.QuotaTimeZone,
            cancellationToken);

        return ResolveTimeZone(id);
    }

    private static TimeZoneInfo ResolveTimeZone(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
