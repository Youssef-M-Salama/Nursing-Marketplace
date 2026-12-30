namespace NursingMarketplace.Business.Common;

public static class PlatformSettingKeys
{
    public const string RequestExpiryHoursBeforeStart =
        "Request.ExpiryHoursBeforeStart";

    public const string QuotaTimeZone = "Quota.TimeZone";

    public const string QuotaRefundOnWithdraw = "Quota.RefundOnWithdraw";

    public const string BookingAutoConfirmHours = "Booking.AutoConfirmHours";

    public const string BookingFreeCancelHours = "Booking.FreeCancelHours";

    public const string ChatReadOnlyAfterDays = "Chat.ReadOnlyAfterDays";

    public const string CommissionPercent = "Commission.Percent";
}
