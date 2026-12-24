using NursingMarketplace.Business.Dtos.Booking;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Offer;
using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IOfferService
{
    Task<OfferResponse> SubmitAsync(
        Guid nurseUserId,
        Guid requestId,
        CreateOfferRequest request,
        CancellationToken cancellationToken = default);

    Task<OfferResponse> UpdateAsync(
        Guid nurseUserId,
        Guid offerId,
        UpdateOfferRequest request,
        CancellationToken cancellationToken = default);

    Task<MessageResponse> WithdrawAsync(
        Guid nurseUserId,
        Guid offerId,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<NurseOfferResponse>> GetMineAsync(
        Guid nurseUserId,
        OfferStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<ClientOfferResponse>> GetForRequestAsync(
        Guid clientUserId,
        Guid requestId,
        OfferSort? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<MessageResponse> RejectAsync(
        Guid clientUserId,
        Guid offerId,
        CancellationToken cancellationToken = default);

    Task<BookingResponse> AcceptAsync(
        Guid clientUserId,
        Guid offerId,
        CancellationToken cancellationToken = default);
}
