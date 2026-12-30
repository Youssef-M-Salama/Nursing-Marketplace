using System.Text;
using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Api.Configuration;

public static class ConfigurationValidator
{
    public static void Validate(IConfiguration configuration)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(
                configuration.GetConnectionString("DefaultConnection")))
        {
            errors.Add("ConnectionStrings:DefaultConnection is missing.");
        }

        var jwtKey = configuration["Jwt:Key"];

        if (string.IsNullOrWhiteSpace(jwtKey)
            || Encoding.UTF8.GetByteCount(jwtKey) < 32)
        {
            errors.Add("Jwt:Key must be at least 32 bytes.");
        }

        if (string.IsNullOrWhiteSpace(configuration["Jwt:Issuer"]))
        {
            errors.Add("Jwt:Issuer is missing.");
        }

        if (string.IsNullOrWhiteSpace(configuration["Jwt:Audience"]))
        {
            errors.Add("Jwt:Audience is missing.");
        }

        if (configuration.GetValue("InitialAdmin:Enabled", true))
        {
            if (string.IsNullOrWhiteSpace(configuration["InitialAdmin:Email"]))
            {
                errors.Add("InitialAdmin:Email is missing.");
            }

            if (string.IsNullOrWhiteSpace(configuration["InitialAdmin:FullName"]))
            {
                errors.Add("InitialAdmin:FullName is missing.");
            }

            var password = configuration["InitialAdmin:Password"];

            if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            {
                errors.Add("InitialAdmin:Password must be at least 8 characters.");
            }

            if (!PhoneNumber.TryNormalize(
                    configuration["InitialAdmin:PhoneNumber"],
                    out _))
            {
                errors.Add(
                    "InitialAdmin:PhoneNumber must be a valid international number (+20...).");
            }
        }

        var paymentProvider = configuration["Payment:Provider"];

        if (string.Equals(
            paymentProvider,
            "Paymob",
            StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(configuration["Payment:Paymob:ApiKey"]))
            {
                errors.Add("Payment:Paymob:ApiKey is missing.");
            }

            if (configuration.GetValue("Payment:Paymob:IntegrationId", 0) <= 0)
            {
                errors.Add("Payment:Paymob:IntegrationId must be positive.");
            }

            if (configuration.GetValue("Payment:Paymob:IframeId", 0) <= 0)
            {
                errors.Add("Payment:Paymob:IframeId must be positive.");
            }

            if (string.IsNullOrWhiteSpace(configuration["Payment:Paymob:HmacSecret"]))
            {
                errors.Add("Payment:Paymob:HmacSecret is missing.");
            }
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                "Invalid application configuration: "
                + string.Join(" ", errors));
        }
    }
}
