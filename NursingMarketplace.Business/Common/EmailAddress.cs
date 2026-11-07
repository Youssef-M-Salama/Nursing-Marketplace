using System.Net.Mail;

namespace NursingMarketplace.Business.Common;

public static class EmailAddress
{
    public static bool TryNormalize(string? email, out string? normalized)
    {
        normalized = null;

        if (string.IsNullOrWhiteSpace(email))
        {
            return true;
        }

        var value = email.Trim().ToLowerInvariant();

        if (value.Length > 256 || !MailAddress.TryCreate(value, out _))
        {
            return false;
        }

        normalized = value;
        return true;
    }
}
