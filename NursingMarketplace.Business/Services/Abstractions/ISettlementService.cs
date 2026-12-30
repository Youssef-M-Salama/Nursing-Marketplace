using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Payment;
using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface ISettlementService
{
    Task EnsureForBookingAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<SettlementResponse>> GetAsync(
        SettlementStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<SettlementResponse> MarkPaidAsync(
        Guid id,
        MarkSettlementPaidRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
