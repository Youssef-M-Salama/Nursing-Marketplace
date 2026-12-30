using System.Globalization;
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

public sealed class PaymobPaymentProvider(
    HttpClient httpClient,
    IOptions<PaymentOptions> options) : IPaymentProvider
{
    private static readonly string[] SignedWebhookFields =
    [
        "amount_cents",
        "created_at",
        "currency",
        "error_occured",
        "has_parent_transaction",
        "id",
        "integration_id",
        "is_3d_secure",
        "is_auth",
        "is_capture",
        "is_refunded",
        "is_standalone_payment",
        "is_voided",
        "order.id",
        "owner",
        "pending",
        "source_data.pan",
        "source_data.sub_type",
        "source_data.type",
        "success"
    ];

    public string Name => "Paymob";

    public async Task<PaymentCheckoutResult> CreateCheckoutAsync(
        PaymentCheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        var settings = RequireOptions();

        var authToken = await GetAuthTokenAsync(settings, cancellationToken);
        var amountCents = ToCents(request.Amount);
        var orderId = await CreateOrderAsync(
            settings,
            authToken,
            request,
            amountCents,
            cancellationToken);
        var paymentToken = await CreatePaymentKeyAsync(
            settings,
            authToken,
            orderId,
            amountCents,
            request.Currency,
            cancellationToken);

        var baseUrl = settings.BaseUrl.TrimEnd('/');
        var checkoutUrl =
            $"{baseUrl}/api/acceptance/iframes/{settings.IframeId}?payment_token={paymentToken}";

        return new PaymentCheckoutResult(
            orderId.ToString(CultureInfo.InvariantCulture),
            checkoutUrl);
    }

    public bool VerifyWebhookSignature(string payload, string? signature)
    {
        var secret = options.Value.Paymob.HmacSecret;

        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        string computed;

        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;
            var obj = root.TryGetProperty("obj", out var objElement)
                ? objElement
                : root;

            var builder = new StringBuilder();

            foreach (var path in SignedWebhookFields)
            {
                builder.Append(ReadPath(obj, path));
            }

            computed = Convert.ToHexString(
                HMACSHA512.HashData(
                    Encoding.UTF8.GetBytes(secret),
                    Encoding.UTF8.GetBytes(builder.ToString())));
        }
        catch (JsonException)
        {
            return false;
        }

        var providedBytes = Encoding.UTF8.GetBytes(
            signature.Trim().ToLowerInvariant());
        var computedBytes = Encoding.UTF8.GetBytes(computed.ToLowerInvariant());

        return providedBytes.Length == computedBytes.Length
            && CryptographicOperations.FixedTimeEquals(
                providedBytes,
                computedBytes);
    }

    public PaymentWebhookEvent? ParseWebhook(string payload)
    {
        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;
            var obj = root.TryGetProperty("obj", out var objElement)
                ? objElement
                : root;

            var transactionId = ReadPath(obj, "id");
            var orderId = ReadPath(obj, "order.id");

            if (string.IsNullOrWhiteSpace(transactionId)
                || string.IsNullOrWhiteSpace(orderId)
                || transactionId.Length > 200
                || orderId.Length > 200)
            {
                return null;
            }

            if (!TryReadBool(obj, "success", out var success))
            {
                return null;
            }

            if (!success)
            {
                if (TryReadBool(obj, "pending", out var pending) && pending)
                {
                    return null;
                }

                return new PaymentWebhookEvent(
                    transactionId,
                    orderId,
                    PaymentStatus.Failed);
            }

            return new PaymentWebhookEvent(
                transactionId,
                orderId,
                PaymentStatus.Paid);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public async Task<PaymentRefundResult> RefundAsync(
        PaymentRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        var settings = RequireOptions();
        var authToken = await GetAuthTokenAsync(settings, cancellationToken);

        var payload = new
        {
            auth_token = authToken,
            transaction_id = request.ProviderTransactionReference
                ?? request.ProviderReference,
            amount_cents = ToCents(request.Amount)
        };

        var response = await PostAsync(
            settings,
            "/api/acceptance/void_refund/refund",
            payload,
            cancellationToken,
            throwOnFailure: false);

        if (!response.IsSuccessStatusCode)
        {
            return new PaymentRefundResult(false, null);
        }

        return new PaymentRefundResult(true, $"paymob-refund-{request.RefundId:N}");
    }

    private PaymobOptions RequireOptions()
    {
        var settings = options.Value.Paymob;

        if (string.IsNullOrWhiteSpace(settings.ApiKey)
            || settings.IntegrationId <= 0
            || settings.IframeId <= 0
            || string.IsNullOrWhiteSpace(settings.HmacSecret))
        {
            throw BusinessException.Conflict(
                "PAYMENT_PROVIDER_NOT_CONFIGURED",
                "The Paymob payment provider is not configured.");
        }

        return settings;
    }

    private async Task<string> GetAuthTokenAsync(
        PaymobOptions settings,
        CancellationToken cancellationToken)
    {
        var response = await PostAsync(
            settings,
            "/api/auth/tokens",
            new { api_key = settings.ApiKey },
            cancellationToken);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));

        if (!document.RootElement.TryGetProperty("token", out var token)
            || string.IsNullOrWhiteSpace(token.GetString()))
        {
            throw ProviderError();
        }

        return token.GetString()!;
    }

    private async Task<long> CreateOrderAsync(
        PaymobOptions settings,
        string authToken,
        PaymentCheckoutRequest request,
        long amountCents,
        CancellationToken cancellationToken)
    {
        var response = await PostAsync(
            settings,
            "/api/ecommerce/orders",
            new
            {
                auth_token = authToken,
                delivery_needed = false,
                amount_cents = amountCents,
                currency = request.Currency,
                merchant_order_id = request.PaymentId.ToString(),
                items = Array.Empty<object>()
            },
            cancellationToken);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));

        if (!document.RootElement.TryGetProperty("id", out var id)
            || !id.TryGetInt64(out var orderId))
        {
            throw ProviderError();
        }

        return orderId;
    }

    private async Task<string> CreatePaymentKeyAsync(
        PaymobOptions settings,
        string authToken,
        long orderId,
        long amountCents,
        string currency,
        CancellationToken cancellationToken)
    {
        var response = await PostAsync(
            settings,
            "/api/acceptance/payment_keys",
            new
            {
                auth_token = authToken,
                amount_cents = amountCents,
                expiration = 3600,
                order_id = orderId,
                currency,
                integration_id = settings.IntegrationId,
                billing_data = new
                {
                    first_name = "Nursing",
                    last_name = "Marketplace",
                    phone_number = "NA",
                    email = "no-reply@example.com",
                    street = "NA",
                    building = "NA",
                    floor = "NA",
                    apartment = "NA",
                    city = "NA",
                    state = "NA",
                    country = "EG",
                    postal_code = "NA"
                }
            },
            cancellationToken);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));

        if (!document.RootElement.TryGetProperty("token", out var token)
            || string.IsNullOrWhiteSpace(token.GetString()))
        {
            throw ProviderError();
        }

        return token.GetString()!;
    }

    private async Task<HttpResponseMessage> PostAsync(
        PaymobOptions settings,
        string path,
        object payload,
        CancellationToken cancellationToken,
        bool throwOnFailure = true)
    {
        using var content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");

        var response = await httpClient.PostAsync(
            $"{settings.BaseUrl.TrimEnd('/')}{path}",
            content,
            cancellationToken);

        if (throwOnFailure && !response.IsSuccessStatusCode)
        {
            throw ProviderError();
        }

        return response;
    }

    private static long ToCents(decimal amount)
        => (long)(Money.Round(amount) * 100m);

    private static BusinessException ProviderError()
        => new(
            "PAYMENT_PROVIDER_ERROR",
            "The payment provider request failed.",
            503);

    private static string ReadPath(JsonElement element, string path)
    {
        var current = element;

        foreach (var segment in path.Split('.'))
        {
            if (current.ValueKind != JsonValueKind.Object
                || !current.TryGetProperty(segment, out current))
            {
                return string.Empty;
            }
        }

        return current.ValueKind switch
        {
            JsonValueKind.String => current.GetString() ?? string.Empty,
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => string.Empty,
            _ => current.GetRawText()
        };
    }

    private static bool TryReadBool(
        JsonElement element,
        string name,
        out bool value)
    {
        value = false;

        if (!element.TryGetProperty(name, out var property))
        {
            return false;
        }

        if (property.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            value = property.GetBoolean();
            return true;
        }

        return property.ValueKind == JsonValueKind.String
            && bool.TryParse(property.GetString(), out value);
    }
}
