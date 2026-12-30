using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Subscription;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface ISubscriptionService
{
    Task<IReadOnlyList<AdminSubscriptionPlanResponse>> GetPlansForAdminAsync(
        CancellationToken cancellationToken = default);

    Task<AdminSubscriptionPlanResponse> CreatePlanAsync(
        SubscriptionPlanRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<AdminSubscriptionPlanResponse> UpdatePlanAsync(
        int id,
        SubscriptionPlanRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<AdminSubscriptionPlanResponse> SetPlanActiveAsync(
        int id,
        bool isActive,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<NurseSubscriptionResponse> GrantAsync(
        Guid nurseProfileId,
        int planId,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubscriptionPlanResponse>> GetActivePlansAsync(
        CancellationToken cancellationToken = default);

    Task<NurseSubscriptionResponse> GetCurrentAsync(
        Guid nurseUserId,
        CancellationToken cancellationToken = default);

    Task<NurseSubscriptionResponse> SubscribeAsync(
        Guid nurseUserId,
        int planId,
        CancellationToken cancellationToken = default);

    Task<MessageResponse> CancelAsync(
        Guid nurseUserId,
        CancellationToken cancellationToken = default);

    Task<int> ExpireDueAsync(CancellationToken cancellationToken = default);

    Task ActivateAfterPaymentAsync(
        Guid subscriptionId,
        CancellationToken cancellationToken = default);

    Task<EffectiveSubscription> ResolveEffectiveAsync(
        Guid nurseProfileId,
        bool createFreeIfMissing,
        CancellationToken cancellationToken = default);
}
