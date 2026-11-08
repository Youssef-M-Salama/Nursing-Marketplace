using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Common;

public static class RequestValidator
{
    public static string Phone(string? phone, ValidationCollector errors)
    {
        try
        {
            return PhoneNumber.Normalize(phone);
        }
        catch (BusinessException exception)
        {
            var message = exception.Errors is not null
                          && exception.Errors.TryGetValue("phone", out var messages)
                          && messages.Length > 0
                ? messages[0]
                : exception.Message;

            errors.Add("phone", message);
            return string.Empty;
        }
    }

    public static string? OptionalEmail(
        string? email,
        ValidationCollector errors)
    {
        if (!EmailAddress.TryNormalize(email, out var normalized))
        {
            errors.Add("email", "Email address is invalid.");
            return null;
        }

        return normalized;
    }

    public static string? RequiredEmail(
        string? email,
        ValidationCollector errors)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            errors.Add("email", "Email is required.");
            return null;
        }

        return OptionalEmail(email, errors);
    }

    public static string FullName(string? fullName, ValidationCollector errors)
    {
        var value = fullName?.Trim();

        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add("fullName", "Full name is required.");
            return string.Empty;
        }

        if (value.Length > 150)
        {
            errors.Add(
                "fullName",
                "Full name must not exceed 150 characters.");
        }

        return value;
    }

    public static string Password(
        string? password,
        ValidationCollector errors,
        string field = "password")
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            errors.Add(field, "Password is required.");
            return string.Empty;
        }

        if (password.Length < 8)
        {
            errors.Add(
                field,
                "Password must be at least 8 characters long.");
        }

        return password;
    }

    public static string VerificationCode(
        string? code,
        ValidationCollector errors,
        string field = "code")
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            errors.Add(field, "Verification code is required.");
            return string.Empty;
        }

        if (code.Length != 6 || !code.All(char.IsAsciiDigit))
        {
            errors.Add(field, "Verification code must be 6 digits.");
        }

        return code;
    }

    public static string Language(
        string? language,
        ValidationCollector errors,
        string field = "preferredLanguage")
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return "ar";
        }

        var value = language.Trim().ToLowerInvariant();

        if (value is not ("ar" or "en"))
        {
            errors.Add(field, "Preferred language must be 'ar' or 'en'.");
            return "ar";
        }

        return value;
    }

    public static string RegistrationRole(
        string? role,
        ValidationCollector errors)
    {
        var match = AppRoles.AssignableOnRegistration
            .FirstOrDefault(candidate => string.Equals(
                candidate,
                role?.Trim(),
                StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            errors.Add("role", "Role must be either Client or Nurse.");
            return string.Empty;
        }

        return match;
    }

    public static void OtpPurpose(OtpPurpose purpose, ValidationCollector errors)
    {
        if (!Enum.IsDefined(purpose))
        {
            errors.Add("purpose", "Purpose is invalid.");
        }
    }

    public static string RequiredName(
        string? value,
        ValidationCollector errors,
        string field,
        int maxLength = 100)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrWhiteSpace(trimmed))
        {
            errors.Add(field, "This field is required.");
            return string.Empty;
        }

        if (trimmed.Length > maxLength)
        {
            errors.Add(
                field,
                $"This field must not exceed {maxLength} characters.");
        }

        return trimmed;
    }

    public static string? OptionalText(
        string? value,
        ValidationCollector errors,
        string field,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();

        if (trimmed.Length > maxLength)
        {
            errors.Add(
                field,
                $"This field must not exceed {maxLength} characters.");
        }

        return trimmed;
    }

    public static IReadOnlyList<int> RequiredIds(
        IEnumerable<int>? ids,
        ValidationCollector errors,
        string field)
    {
        var values = ids?.Distinct().ToList() ?? [];

        if (values.Count == 0)
        {
            errors.Add(field, "At least one identifier is required.");
            return values;
        }

        if (values.Any(id => id <= 0))
        {
            errors.Add(field, "Identifiers must be positive numbers.");
        }

        return values;
    }

    public static string? OptionalRoleFilter(
        string? role,
        ValidationCollector errors)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            return null;
        }

        var value = role.Trim();

        var match = new[]
            {
                AppRoles.Client,
                AppRoles.Nurse,
                AppRoles.Admin
            }
            .FirstOrDefault(candidate => string.Equals(
                candidate,
                value,
                StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            errors.Add("role", "Role must be Client, Nurse, or Admin.");
            return null;
        }

        return match;
    }
}
