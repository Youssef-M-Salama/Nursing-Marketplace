using NursingMarketplace.Business.Dtos.Payment;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IRefundService
{
    Task<RefundResponse> RefundAsync(
        Guid paymentId,
        RefundPaymentRequest request,
        Guid actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<RefundResponse?> RefundForCancellationAsync(
        Guid bookingId,
        string reason,
        CancellationToken cancellationToken = default);
}
