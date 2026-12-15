using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Dtos.Subscription;

/// <summary>
/// Payload for creating or updating a subscription plan.
/// </summary>
public sealed class SubscriptionPlanRequest
{
    /// <summary>
    /// Plan display name (maximum 100 characters).
    /// </summary>
    /// <example>Monthly</example>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Plan price. Must be zero or greater.
    /// </summary>
    /// <example>199</example>
    public decimal Price { get; set; }

    /// <summary>
    /// Plan duration in days. Null means the plan never expires.
    /// </summary>
    /// <example>30</example>
    public int? DurationDays { get; set; }

    /// <summary>
    /// Maximum number of offers per quota period. Ignored when unlimited.
    /// </summary>
    /// <example>5</example>
    public int? OfferQuota { get; set; }

    /// <summary>
    /// Whether the plan allows an unlimited number of offers.
    /// </summary>
    public bool IsUnlimited { get; set; }

    /// <summary>
    /// Quota reset period: <c>Daily</c> or <c>PerSubscription</c>.
    /// </summary>
    public QuotaPeriod QuotaPeriod { get; set; }

    /// <summary>
    /// Whether the plan is available to subscribe to.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Payload for a nurse subscribing to a plan.
/// </summary>
public sealed class SubscribeRequest
{
    /// <summary>
    /// Identifier of the plan to subscribe to.
    /// </summary>
    /// <example>2</example>
    public int PlanId { get; set; }
}

/// <summary>
/// Payload for an admin granting a plan to a nurse.
/// </summary>
public sealed class GrantSubscriptionRequest
{
    /// <summary>
    /// Identifier of the plan to grant.
    /// </summary>
    /// <example>2</example>
    public int PlanId { get; set; }
}

/// <summary>
/// Subscription plan as seen by an admin, including the Free flag.
/// </summary>
public sealed class AdminSubscriptionPlanResponse
{
    /// <summary>
    /// Plan identifier.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Plan display name.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Plan price.
    /// </summary>
    public decimal Price { get; init; }

    /// <summary>
    /// Duration in days, or null when the plan never expires.
    /// </summary>
    public int? DurationDays { get; init; }

    /// <summary>
    /// Offer quota per period, or null when unlimited.
    /// </summary>
    public int? OfferQuota { get; init; }

    /// <summary>
    /// Whether the plan allows unlimited offers.
    /// </summary>
    public bool IsUnlimited { get; init; }

    /// <summary>
    /// Quota reset period.
    /// </summary>
    public QuotaPeriod QuotaPeriod { get; init; }

    /// <summary>
    /// Whether this is the default Free plan.
    /// </summary>
    public bool IsFree { get; init; }

    /// <summary>
    /// Whether the plan is available to subscribe to.
    /// </summary>
    public bool IsActive { get; init; }

    /// <summary>
    /// Creation timestamp (UTC).
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// Last update timestamp (UTC).
    /// </summary>
    public DateTime? UpdatedAt { get; init; }
}

/// <summary>
/// Subscription plan as seen by a nurse.
/// </summary>
public sealed class SubscriptionPlanResponse
{
    /// <summary>
    /// Plan identifier.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Plan display name.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Plan price.
    /// </summary>
    public decimal Price { get; init; }

    /// <summary>
    /// Duration in days, or null when the plan never expires.
    /// </summary>
    public int? DurationDays { get; init; }

    /// <summary>
    /// Offer quota per period, or null when unlimited.
    /// </summary>
    public int? OfferQuota { get; init; }

    /// <summary>
    /// Whether the plan allows unlimited offers.
    /// </summary>
    public bool IsUnlimited { get; init; }

    /// <summary>
    /// Quota reset period.
    /// </summary>
    public QuotaPeriod QuotaPeriod { get; init; }
}

/// <summary>
/// A nurse's subscription row, including the terms captured at purchase.
/// </summary>
public sealed class NurseSubscriptionResponse
{
    /// <summary>
    /// Subscription identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Identifier of the plan the subscription was created from.
    /// </summary>
    public int PlanId { get; init; }

    /// <summary>
    /// Snapshot of the plan name.
    /// </summary>
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Snapshot of the plan price.
    /// </summary>
    public decimal Price { get; init; }

    /// <summary>
    /// Snapshot of the offer quota.
    /// </summary>
    public int? OfferQuota { get; init; }

    /// <summary>
    /// Snapshot of the unlimited flag.
    /// </summary>
    public bool IsUnlimited { get; init; }

    /// <summary>
    /// Snapshot of the quota reset period.
    /// </summary>
    public QuotaPeriod QuotaPeriod { get; init; }

    /// <summary>
    /// Subscription start (UTC).
    /// </summary>
    public DateTime StartsAt { get; init; }

    /// <summary>
    /// Subscription end (UTC), or null when it never expires.
    /// </summary>
    public DateTime? EndsAt { get; init; }

    /// <summary>
    /// Subscription status.
    /// </summary>
    public SubscriptionStatus Status { get; init; }

    /// <summary>
    /// Creation timestamp (UTC).
    /// </summary>
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Current offer quota state for a nurse.
/// </summary>
public sealed class QuotaStatus
{
    /// <summary>
    /// Name of the plan currently in effect.
    /// </summary>
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Offers already used in the current period.
    /// </summary>
    public int Used { get; init; }

    /// <summary>
    /// Offer limit for the current period, or null when unlimited.
    /// </summary>
    public int? Limit { get; init; }

    /// <summary>
    /// Offers left in the current period, or null when unlimited.
    /// </summary>
    public int? Remaining { get; init; }

    /// <summary>
    /// Whether the current plan allows unlimited offers.
    /// </summary>
    public bool IsUnlimited { get; init; }

    /// <summary>
    /// Quota reset period.
    /// </summary>
    public QuotaPeriod Period { get; init; }

    /// <summary>
    /// When the quota next resets (UTC), or null when it does not reset.
    /// </summary>
    public DateTime? ResetsAt { get; init; }
}

/// <summary>
/// Effective subscription terms used by the quota engine.
/// </summary>
public sealed class EffectiveSubscription
{
    /// <summary>
    /// Subscription identifier, or an empty Guid when no row exists.
    /// </summary>
    public Guid SubscriptionId { get; init; }

    /// <summary>
    /// Nurse profile identifier.
    /// </summary>
    public Guid NurseProfileId { get; init; }

    /// <summary>
    /// Plan identifier.
    /// </summary>
    public int PlanId { get; init; }

    /// <summary>
    /// Plan name.
    /// </summary>
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Offer quota, or null when unlimited.
    /// </summary>
    public int? OfferQuota { get; init; }

    /// <summary>
    /// Whether the plan allows unlimited offers.
    /// </summary>
    public bool IsUnlimited { get; init; }

    /// <summary>
    /// Quota reset period.
    /// </summary>
    public QuotaPeriod QuotaPeriod { get; init; }

    /// <summary>
    /// Subscription end (UTC), or null when it never expires.
    /// </summary>
    public DateTime? EndsAt { get; init; }

    /// <summary>
    /// Whether the plan is the default Free plan.
    /// </summary>
    public bool IsFree { get; init; }
}
