using NursingMarketplace.Business.Dtos.Payment;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IPaymentProvider
{
    string Name { get; }

    Task<PaymentCheckoutResult> CreateCheckoutAsync(
        PaymentCheckoutRequest request,
        CancellationToken cancellationToken = default);

    bool VerifyWebhookSignature(string payload, string? signature);

    PaymentWebhookEvent? ParseWebhook(string payload);

    Task<PaymentRefundResult> RefundAsync(
        PaymentRefundRequest request,
        CancellationToken cancellationToken = default);
}
