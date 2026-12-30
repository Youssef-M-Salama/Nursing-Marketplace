using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Payment;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IPaymentService
{
    Task<PaymentCheckoutResponse> CreateBookingPaymentAsync(
        Guid clientUserId,
        Guid bookingId,
        CancellationToken cancellationToken = default);

    Task<SubscriptionCheckoutResponse> CreateSubscriptionCheckoutAsync(
        Guid nurseUserId,
        int planId,
        CancellationToken cancellationToken = default);

    Task<PaymentWebhookResponse> ProcessWebhookAsync(
        string provider,
        string payload,
        string? signature,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<PaymentResponse>> GetMineAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentResponse>> GetForBookingAsync(
        Guid userId,
        string role,
        Guid bookingId,
        CancellationToken cancellationToken = default);
}
