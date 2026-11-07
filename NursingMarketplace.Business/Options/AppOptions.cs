namespace NursingMarketplace.Business.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 30;
}

public sealed class OtpOptions
{
    public const string SectionName = "Otp";

    public int ExpiryMinutes { get; set; } = 5;

    public int MaxAttempts { get; set; } = 5;

    public int ResendCooldownSeconds { get; set; } = 60;

    public string? HashKey { get; set; }
}

public sealed class SmsOptions
{
    public const string SectionName = "Sms";

    public bool LogMessages { get; set; } = true;
}
