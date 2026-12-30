namespace NursingMarketplace.Business.Services.Abstractions;

public interface IPaymentProviderRegistry
{
    string Currency { get; }

    IPaymentProvider GetActive();

    IPaymentProvider? FindByName(string name);
}
