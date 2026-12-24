using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Common;

public static class BookingStatusMachine
{
    public static void EnsureCanStart(BookingStatus status)
    {
        if (status != BookingStatus.Confirmed)
        {
            throw InvalidTransition();
        }
    }

    public static void EnsureCanConfirmCompletion(BookingStatus status)
    {
        if (status != BookingStatus.InProgress)
        {
            throw InvalidTransition();
        }
    }

    public static void EnsureCanCancel(BookingStatus status, bool isAdmin)
    {
        if (status == BookingStatus.Confirmed)
        {
            return;
        }

        if (status == BookingStatus.InProgress && isAdmin)
        {
            return;
        }

        throw InvalidTransition();
    }

    private static BusinessException InvalidTransition()
        => BusinessException.Conflict(
            "INVALID_BOOKING_TRANSITION",
            "The booking cannot transition from its current status.");
}
