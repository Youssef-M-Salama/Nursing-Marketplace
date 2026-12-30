namespace NursingMarketplace.Business.Options;

public sealed class PaymentOptions
{
    public const string SectionName = "Payment";

    public string Provider { get; set; } = "Fake";

    public string Currency { get; set; } = "EGP";

    public string FakeWebhookSecret { get; set; } = string.Empty;

    public PaymobOptions Paymob { get; set; } = new();
}

public sealed class PaymobOptions
{
    public string BaseUrl { get; set; } = "https://accept.paymob.com";

    public string ApiKey { get; set; } = string.Empty;

    public int IntegrationId { get; set; }

    public int IframeId { get; set; }

    public string HmacSecret { get; set; } = string.Empty;

    public int RequestTimeoutSeconds { get; set; } = 30;
}
