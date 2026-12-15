using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Data;

public static class SubscriptionPlanSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext db,
        IClock clock,
        CancellationToken cancellationToken = default)
    {
        var existingNames = await db.SubscriptionPlans
            .Select(p => p.Name)
            .ToListAsync(cancellationToken);

        var existing = existingNames.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var now = clock.UtcNow;

        foreach (var plan in Defaults)
        {
            if (existing.Contains(plan.Name))
            {
                continue;
            }

            db.SubscriptionPlans.Add(new SubscriptionPlan
            {
                Name = plan.Name,
                Price = plan.Price,
                DurationDays = plan.DurationDays,
                OfferQuota = plan.OfferQuota,
                IsUnlimited = plan.IsUnlimited,
                QuotaPeriod = plan.QuotaPeriod,
                IsFree = plan.IsFree,
                IsActive = true,
                CreatedAt = now
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public static IReadOnlyList<SubscriptionPlanSeed> Defaults { get; } =
    [
        new(
            "Free",
            0m,
            null,
            2,
            false,
            QuotaPeriod.Daily,
            true),
        new(
            "Monthly",
            199m,
            30,
            5,
            false,
            QuotaPeriod.PerSubscription,
            false),
        new(
            "Yearly",
            1499m,
            365,
            null,
            true,
            QuotaPeriod.PerSubscription,
            false)
    ];
}

public sealed record SubscriptionPlanSeed(
    string Name,
    decimal Price,
    int? DurationDays,
    int? OfferQuota,
    bool IsUnlimited,
    QuotaPeriod QuotaPeriod,
    bool IsFree);
