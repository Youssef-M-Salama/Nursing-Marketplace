using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Payment;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Options;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class FakePaymentProvider(IOptions<PaymentOptions> options)
    : IPaymentProvider
{
    public string Name => "Fake";

    public Task<PaymentCheckoutResult> CreateCheckoutAsync(
        PaymentCheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        var reference = $"fake-{request.PaymentId:N}";

        return Task.FromResult(new PaymentCheckoutResult(
            reference,
            $"https://checkout.fake-payments.local/pay/{reference}"));
    }

    public bool VerifyWebhookSignature(string payload, string? signature)
    {
        var secret = options.Value.FakeWebhookSecret;

        if (string.IsNullOrEmpty(secret) || string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        var provided = signature.Trim();

        if (provided.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
        {
            provided = provided["sha256=".Length..];
        }

        var expected = Convert.ToHexString(
            HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(secret),
                Encoding.UTF8.GetBytes(payload)));

        var providedBytes = Encoding.UTF8.GetBytes(provided.ToLowerInvariant());
        var expectedBytes = Encoding.UTF8.GetBytes(expected.ToLowerInvariant());

        return providedBytes.Length == expectedBytes.Length
            && CryptographicOperations.FixedTimeEquals(
                providedBytes,
                expectedBytes);
    }

    public PaymentWebhookEvent? ParseWebhook(string payload)
    {
        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;

            if (!TryGetString(root, "eventId", out var eventId)
                || !TryGetString(root, "providerReference", out var reference)
                || !TryGetString(root, "status", out var status))
            {
                return null;
            }

            var paymentStatus = status.ToLowerInvariant() switch
            {
                "paid" => PaymentStatus.Paid,
                "failed" => PaymentStatus.Failed,
                _ => (PaymentStatus?)null
            };

            if (paymentStatus is null
                || eventId.Length > 200
                || reference.Length > 200)
            {
                return null;
            }

            return new PaymentWebhookEvent(
                eventId,
                reference,
                paymentStatus.Value);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public Task<PaymentRefundResult> RefundAsync(
        PaymentRefundRequest request,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new PaymentRefundResult(
            true,
            $"fake-refund-{request.RefundId:N}"));

    private static bool TryGetString(
        JsonElement root,
        string name,
        out string value)
    {
        value = string.Empty;

        if (!root.TryGetProperty(name, out var property)
            || property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(value);
    }
}
