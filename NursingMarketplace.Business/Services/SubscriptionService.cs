using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Subscription;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class SubscriptionService(
    ApplicationDbContext db,
    IClock clock,
    IAuditService auditService) : ISubscriptionService
{
    public async Task<IReadOnlyList<AdminSubscriptionPlanResponse>> GetPlansForAdminAsync(
        CancellationToken cancellationToken = default)
    {
        var plans = await db.SubscriptionPlans
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);

        return plans.Select(ToAdminResponse).ToList();
    }

    public async Task<AdminSubscriptionPlanResponse> CreatePlanAsync(
        SubscriptionPlanRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var plan = ValidatePlan(request);

        var now = clock.UtcNow;

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        var entity = new SubscriptionPlan
        {
            Name = plan.Name,
            Price = plan.Price,
            DurationDays = plan.DurationDays,
            OfferQuota = plan.OfferQuota,
            IsUnlimited = plan.IsUnlimited,
            QuotaPeriod = plan.QuotaPeriod,
            IsFree = false,
            IsActive = plan.IsActive,
            CreatedAt = now
        };

        db.SubscriptionPlans.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.SubscriptionPlanCreated",
            nameof(SubscriptionPlan),
            null,
            new { entity.Id, entity.Name, entity.Price, entity.IsUnlimited },
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return ToAdminResponse(entity);
    }

    public async Task<AdminSubscriptionPlanResponse> UpdatePlanAsync(
        int id,
        SubscriptionPlanRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var plan = ValidatePlan(request);

        var entity = await db.SubscriptionPlans
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw PlanNotFound();

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        entity.Name = plan.Name;
        entity.Price = plan.Price;
        entity.DurationDays = plan.DurationDays;
        entity.OfferQuota = plan.OfferQuota;
        entity.IsUnlimited = plan.IsUnlimited;
        entity.QuotaPeriod = plan.QuotaPeriod;
        entity.IsActive = plan.IsActive;
        entity.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.SubscriptionPlanUpdated",
            nameof(SubscriptionPlan),
            null,
            new { entity.Id, entity.Name, entity.Price, entity.IsUnlimited },
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return ToAdminResponse(entity);
    }

    public async Task<AdminSubscriptionPlanResponse> SetPlanActiveAsync(
        int id,
        bool isActive,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var entity = await db.SubscriptionPlans
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw PlanNotFound();

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        entity.IsActive = isActive;
        entity.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.SubscriptionPlanStatusChanged",
            nameof(SubscriptionPlan),
            null,
            new { entity.Id, entity.IsActive },
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return ToAdminResponse(entity);
    }

    public async Task<NurseSubscriptionResponse> GrantAsync(
        Guid nurseProfileId,
        int planId,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var profileExists = await db.NurseProfiles
            .AnyAsync(p => p.Id == nurseProfileId, cancellationToken);

        if (!profileExists)
        {
            throw NurseNotFound();
        }

        var plan = await db.SubscriptionPlans
            .SingleOrDefaultAsync(p => p.Id == planId, cancellationToken)
            ?? throw PlanNotFound();

        var now = clock.UtcNow;

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        var pending = await db.NurseSubscriptions
            .Where(s => s.NurseProfileId == nurseProfileId
                && s.PlanId == planId
                && s.Status == SubscriptionStatus.PendingPayment)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        NurseSubscription subscription;

        if (pending is not null)
        {
            pending.Status = SubscriptionStatus.Active;
            pending.GrantedByUserId = actorUserId;
            pending.StartsAt = now;
            pending.EndsAt = ComputeEndsAt(plan.DurationDays, now);
            subscription = pending;
        }
        else
        {
            subscription = BuildSubscription(
                nurseProfileId,
                plan,
                now,
                SubscriptionStatus.Active,
                actorUserId);

            db.NurseSubscriptions.Add(subscription);
        }

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            actorUserId,
            "Admin.NurseSubscriptionGranted",
            nameof(NurseSubscription),
            subscription.Id,
            new
            {
                subscription.NurseProfileId,
                subscription.PlanId,
                subscription.PlanName,
                subscription.Status
            },
            ipAddress,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return ToResponse(subscription);
    }

    public async Task<IReadOnlyList<SubscriptionPlanResponse>> GetActivePlansAsync(
        CancellationToken cancellationToken = default)
    {
        var plans = await db.SubscriptionPlans
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Price)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

        return plans.Select(ToPlanResponse).ToList();
    }

    public async Task<NurseSubscriptionResponse> GetCurrentAsync(
        Guid nurseUserId,
        CancellationToken cancellationToken = default)
    {
        var profile = await FindProfileAsync(nurseUserId, cancellationToken)
            ?? throw NurseNotFound();

        var active = await ResolveActiveEntityAsync(
            profile.Id,
            createFreeIfMissing: true,
            cancellationToken);

        var pending = await db.NurseSubscriptions
            .AsNoTracking()
            .Where(s => s.NurseProfileId == profile.Id
                && s.Status == SubscriptionStatus.PendingPayment)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var freePlan = await GetFreePlanAsync(cancellationToken);
        var activeIsFree = freePlan is not null && active.PlanId == freePlan.Id;

        if (pending is not null && activeIsFree)
        {
            return ToResponse(pending);
        }

        return ToResponse(active);
    }

    public async Task<NurseSubscriptionResponse> SubscribeAsync(
        Guid nurseUserId,
        int planId,
        CancellationToken cancellationToken = default)
    {
        var profile = await FindProfileAsync(nurseUserId, cancellationToken)
            ?? throw NurseNotFound();

        var plan = await db.SubscriptionPlans
            .SingleOrDefaultAsync(p => p.Id == planId, cancellationToken)
            ?? throw PlanNotFound();

        if (!plan.IsActive)
        {
            throw BusinessException.Conflict(
                "PLAN_INACTIVE",
                "The subscription plan is not available.");
        }

        if (plan.IsFree)
        {
            throw BusinessException.Conflict(
                "PLAN_IS_FREE",
                "The Free plan is applied automatically and cannot be purchased.");
        }

        var now = clock.UtcNow;

        var pending = await db.NurseSubscriptions
            .Where(s => s.NurseProfileId == profile.Id
                && s.Status == SubscriptionStatus.PendingPayment)
            .ToListAsync(cancellationToken);

        foreach (var row in pending)
        {
            row.Status = SubscriptionStatus.Cancelled;
            row.EndsAt = now;
        }

        var subscription = BuildSubscription(
            profile.Id,
            plan,
            now,
            SubscriptionStatus.PendingPayment,
            null);

        db.NurseSubscriptions.Add(subscription);
        await db.SaveChangesAsync(cancellationToken);

        return ToResponse(subscription);
    }

    public async Task<MessageResponse> CancelAsync(
        Guid nurseUserId,
        CancellationToken cancellationToken = default)
    {
        var profile = await FindProfileAsync(nurseUserId, cancellationToken)
            ?? throw NurseNotFound();

        var now = clock.UtcNow;

        var subscription = await db.NurseSubscriptions
            .Where(s => s.NurseProfileId == profile.Id
                && (s.Status == SubscriptionStatus.PendingPayment
                    || (s.Status == SubscriptionStatus.Active
                        && (s.EndsAt == null || s.EndsAt > now))))
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw BusinessException.NotFound(
                "SUBSCRIPTION_NOT_FOUND",
                "No subscription is available to cancel.");

        var freePlan = await GetFreePlanAsync(cancellationToken);

        if (freePlan is not null && subscription.PlanId == freePlan.Id)
        {
            throw BusinessException.Conflict(
                "CANNOT_CANCEL_FREE_SUBSCRIPTION",
                "The Free plan cannot be cancelled.");
        }

        subscription.Status = SubscriptionStatus.Cancelled;
        subscription.EndsAt = now;

        await db.SaveChangesAsync(cancellationToken);

        return new MessageResponse { Message = "Subscription cancelled." };
    }

    public async Task<int> ExpireDueAsync(
        CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;

        var due = await db.NurseSubscriptions
            .Where(s => s.Status == SubscriptionStatus.Active
                && s.EndsAt != null
                && s.EndsAt <= now)
            .ToListAsync(cancellationToken);

        foreach (var subscription in due)
        {
            subscription.Status = SubscriptionStatus.Expired;
        }

        if (due.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return due.Count;
    }

    public async Task ActivateAfterPaymentAsync(
        Guid subscriptionId,
        CancellationToken cancellationToken = default)
    {
        var subscription = await db.NurseSubscriptions
            .Include(s => s.Plan)
            .SingleOrDefaultAsync(s => s.Id == subscriptionId, cancellationToken);

        if (subscription is null
            || subscription.Status != SubscriptionStatus.PendingPayment)
        {
            return;
        }

        var now = clock.UtcNow;

        subscription.Status = SubscriptionStatus.Active;
        subscription.StartsAt = now;
        subscription.EndsAt = ComputeEndsAt(
            subscription.Plan.DurationDays,
            now);

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<EffectiveSubscription> ResolveEffectiveAsync(
        Guid nurseProfileId,
        bool createFreeIfMissing,
        CancellationToken cancellationToken = default)
    {
        var entity = await ResolveActiveEntityAsync(
            nurseProfileId,
            createFreeIfMissing,
            cancellationToken);

        var freePlan = await GetFreePlanAsync(cancellationToken);
        var isFree = freePlan is not null && entity.PlanId == freePlan.Id;

        if (isFree)
        {
            return new EffectiveSubscription
            {
                SubscriptionId = entity.Id,
                NurseProfileId = nurseProfileId,
                PlanId = freePlan!.Id,
                PlanName = freePlan.Name,
                OfferQuota = freePlan.OfferQuota,
                IsUnlimited = freePlan.IsUnlimited,
                QuotaPeriod = freePlan.QuotaPeriod,
                EndsAt = entity.EndsAt,
                IsFree = true
            };
        }

        return new EffectiveSubscription
        {
            SubscriptionId = entity.Id,
            NurseProfileId = nurseProfileId,
            PlanId = entity.PlanId,
            PlanName = entity.PlanName,
            OfferQuota = entity.OfferQuota,
            IsUnlimited = entity.IsUnlimited,
            QuotaPeriod = entity.QuotaPeriod,
            EndsAt = entity.EndsAt,
            IsFree = false
        };
    }

    private async Task<NurseSubscription> ResolveActiveEntityAsync(
        Guid nurseProfileId,
        bool createFreeIfMissing,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        var active = await db.NurseSubscriptions
            .Where(s => s.NurseProfileId == nurseProfileId
                && s.Status == SubscriptionStatus.Active
                && s.StartsAt <= now
                && (s.EndsAt == null || s.EndsAt > now))
            .OrderByDescending(s => s.StartsAt)
            .ThenByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (active is not null)
        {
            return active;
        }

        var freePlan = await GetFreePlanAsync(cancellationToken)
            ?? throw BusinessException.Conflict(
                "FREE_PLAN_MISSING",
                "The default Free subscription plan is not configured.");

        if (!createFreeIfMissing)
        {
            return BuildSubscription(
                nurseProfileId,
                freePlan,
                now,
                SubscriptionStatus.Active,
                null);
        }

        var created = BuildSubscription(
            nurseProfileId,
            freePlan,
            now,
            SubscriptionStatus.Active,
            null);

        db.NurseSubscriptions.Add(created);
        await db.SaveChangesAsync(cancellationToken);

        return created;
    }

    private Task<SubscriptionPlan?> GetFreePlanAsync(
        CancellationToken cancellationToken)
        => db.SubscriptionPlans
            .AsNoTracking()
            .Where(p => p.IsFree)
            .OrderBy(p => p.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private Task<NurseProfile?> FindProfileAsync(
        Guid nurseUserId,
        CancellationToken cancellationToken)
        => db.NurseProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                p => p.UserId == nurseUserId,
                cancellationToken);

    private static NurseSubscription BuildSubscription(
        Guid nurseProfileId,
        SubscriptionPlan plan,
        DateTime now,
        SubscriptionStatus status,
        Guid? grantedByUserId)
        => new()
        {
            NurseProfileId = nurseProfileId,
            PlanId = plan.Id,
            PlanName = plan.Name,
            Price = plan.Price,
            OfferQuota = plan.IsUnlimited ? null : plan.OfferQuota,
            IsUnlimited = plan.IsUnlimited,
            QuotaPeriod = plan.QuotaPeriod,
            StartsAt = now,
            EndsAt = ComputeEndsAt(plan.DurationDays, now),
            Status = status,
            GrantedByUserId = grantedByUserId,
            CreatedAt = now
        };

    private static DateTime? ComputeEndsAt(int? durationDays, DateTime now)
        => durationDays is { } days && days > 0
            ? now.AddDays(days)
            : null;

    private static ValidatedPlan ValidatePlan(SubscriptionPlanRequest request)
    {
        var errors = new ValidationCollector();

        var name = RequestValidator.RequiredName(
            request.Name,
            errors,
            "name",
            100);

        if (request.Price < 0)
        {
            errors.Add("price", "Price must be zero or greater.");
        }

        if (request.DurationDays is { } days && days <= 0)
        {
            errors.Add(
                "durationDays",
                "Duration must be greater than zero when provided.");
        }

        if (!request.IsUnlimited
            && (request.OfferQuota is null || request.OfferQuota <= 0))
        {
            errors.Add(
                "offerQuota",
                "Offer quota must be greater than zero unless the plan is unlimited.");
        }

        if (!Enum.IsDefined(request.QuotaPeriod))
        {
            errors.Add(
                "quotaPeriod",
                "Quota period must be Daily or PerSubscription.");
        }

        errors.ThrowIfAny();

        return new ValidatedPlan(
            name,
            request.Price,
            request.DurationDays,
            request.IsUnlimited ? null : request.OfferQuota,
            request.IsUnlimited,
            request.QuotaPeriod,
            request.IsActive);
    }

    private static AdminSubscriptionPlanResponse ToAdminResponse(
        SubscriptionPlan plan)
        => new()
        {
            Id = plan.Id,
            Name = plan.Name,
            Price = plan.Price,
            DurationDays = plan.DurationDays,
            OfferQuota = plan.OfferQuota,
            IsUnlimited = plan.IsUnlimited,
            QuotaPeriod = plan.QuotaPeriod,
            IsFree = plan.IsFree,
            IsActive = plan.IsActive,
            CreatedAt = plan.CreatedAt,
            UpdatedAt = plan.UpdatedAt
        };

    private static SubscriptionPlanResponse ToPlanResponse(
        SubscriptionPlan plan)
        => new()
        {
            Id = plan.Id,
            Name = plan.Name,
            Price = plan.Price,
            DurationDays = plan.DurationDays,
            OfferQuota = plan.OfferQuota,
            IsUnlimited = plan.IsUnlimited,
            QuotaPeriod = plan.QuotaPeriod
        };

    private static NurseSubscriptionResponse ToResponse(
        NurseSubscription subscription)
        => new()
        {
            Id = subscription.Id,
            PlanId = subscription.PlanId,
            PlanName = subscription.PlanName,
            Price = subscription.Price,
            OfferQuota = subscription.OfferQuota,
            IsUnlimited = subscription.IsUnlimited,
            QuotaPeriod = subscription.QuotaPeriod,
            StartsAt = subscription.StartsAt,
            EndsAt = subscription.EndsAt,
            Status = subscription.Status,
            CreatedAt = subscription.CreatedAt
        };

    private static BusinessException PlanNotFound()
        => BusinessException.NotFound(
            "PLAN_NOT_FOUND",
            "The subscription plan was not found.");

    private static BusinessException NurseNotFound()
        => BusinessException.NotFound(
            "NURSE_NOT_FOUND",
            "The nurse profile was not found.");

    private sealed record ValidatedPlan(
        string Name,
        decimal Price,
        int? DurationDays,
        int? OfferQuota,
        bool IsUnlimited,
        QuotaPeriod QuotaPeriod,
        bool IsActive);
}
