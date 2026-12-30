namespace NursingMarketplace.Business.Dtos.Admin;

/// <summary>
/// Platform settings visible to administrators.
/// </summary>
public sealed class AdminSettingsResponse
{
    /// <summary>
    /// Platform commission percentage applied to completed bookings.
    /// </summary>
    public decimal CommissionPercent { get; init; }

    /// <summary>
    /// Hours before booking start after which unpaid requests expire.
    /// </summary>
    public int RequestExpiryHoursBeforeStart { get; init; }

    /// <summary>
    /// Hours after an in-progress booking ends before it auto-completes.
    /// </summary>
    public int BookingAutoConfirmHours { get; init; }

    /// <summary>
    /// Hours before booking start within which cancellation is free.
    /// </summary>
    public int BookingFreeCancelHours { get; init; }

    /// <summary>
    /// Days after booking completion before chat becomes read-only.
    /// </summary>
    public int ChatReadOnlyAfterDays { get; init; }

    /// <summary>
    /// IANA time zone used for quota resets.
    /// </summary>
    public string QuotaTimeZone { get; init; } = string.Empty;

    /// <summary>
    /// Whether offer quota is restored when a nurse withdraws an offer.
    /// </summary>
    public bool QuotaRefundOnWithdraw { get; init; }
}

/// <summary>
/// Admin payload for updating platform settings. Omitted fields are left unchanged.
/// </summary>
public sealed class UpdateAdminSettingsRequest
{
    /// <summary>
    /// Platform commission percentage, between 0 and 100.
    /// </summary>
    /// <example>10</example>
    public decimal? CommissionPercent { get; set; }

    /// <summary>
    /// Hours before a request start when it expires.
    /// </summary>
    /// <example>2</example>
    public int? RequestExpiryHoursBeforeStart { get; set; }

    /// <summary>
    /// Hours after booking end before automatic completion.
    /// </summary>
    /// <example>24</example>
    public int? BookingAutoConfirmHours { get; set; }

    /// <summary>
    /// Hours before booking start for free cancellation.
    /// </summary>
    /// <example>24</example>
    public int? BookingFreeCancelHours { get; set; }

    /// <summary>
    /// Days after completion before chat becomes read-only.
    /// </summary>
    /// <example>7</example>
    public int? ChatReadOnlyAfterDays { get; set; }

    /// <summary>
    /// IANA time zone used for daily quota resets.
    /// </summary>
    /// <example>Africa/Cairo</example>
    public string? QuotaTimeZone { get; set; }

    /// <summary>
    /// Whether offer quota is restored when an offer is withdrawn.
    /// </summary>
    public bool? QuotaRefundOnWithdraw { get; set; }
}
