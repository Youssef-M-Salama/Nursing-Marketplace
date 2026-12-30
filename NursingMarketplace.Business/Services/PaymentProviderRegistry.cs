using Microsoft.Extensions.Options;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Options;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class PaymentProviderRegistry(
    IEnumerable<IPaymentProvider> providers,
    IOptions<PaymentOptions> options) : IPaymentProviderRegistry
{
    public string Currency
    {
        get
        {
            var currency = options.Value.Currency?.Trim().ToUpperInvariant();

            return string.IsNullOrWhiteSpace(currency)
                ? "EGP"
                : currency;
        }
    }

    public IPaymentProvider GetActive()
    {
        var provider = FindByName(options.Value.Provider)
            ?? throw BusinessException.Conflict(
                "PAYMENT_PROVIDER_NOT_CONFIGURED",
                "The configured payment provider is not available.");

        return provider;
    }

    public IPaymentProvider? FindByName(string name)
        => providers.FirstOrDefault(provider => string.Equals(
            provider.Name,
            name?.Trim(),
            StringComparison.OrdinalIgnoreCase));
}
