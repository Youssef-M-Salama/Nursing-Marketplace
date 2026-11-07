using System.Text.RegularExpressions;

namespace NursingMarketplace.Business.Common;

public static partial class PhoneNumber
{
    [GeneratedRegex(@"^\+[1-9]\d{7,14}$")]
    private static partial Regex E164Regex();

    public static string Normalize(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            throw BusinessException.Validation(
                new Dictionary<string, string[]>
                {
                    ["phone"] = ["Phone number is required."]
                });
        }

        var value = phone.Trim().Replace(" ", string.Empty)
            .Replace("-", string.Empty)
            .Replace("(", string.Empty)
            .Replace(")", string.Empty);

        if (value.StartsWith("00", StringComparison.Ordinal))
        {
            value = "+" + value[2..];
        }

        if (value.StartsWith("0", StringComparison.Ordinal))
        {
            value = "+20" + value[1..];
        }

        if (!E164Regex().IsMatch(value))
        {
            throw BusinessException.Validation(
                new Dictionary<string, string[]>
                {
                    ["phone"] = ["Phone number must be a valid international number (+20...)."]
                });
        }

        return value;
    }

    public static bool TryNormalize(string? phone, out string normalized)
    {
        try
        {
            normalized = Normalize(phone);
            return true;
        }
        catch (BusinessException)
        {
            normalized = string.Empty;
            return false;
        }
    }

    public static string Mask(string phone)
        => phone.Length <= 6
            ? "***"
            : phone[..4] + new string('*', phone.Length - 7) + phone[^3..];
}
