using NursingMarketplace.Business.Entities;

namespace NursingMarketplace.Business.Services;

internal static class NurseAvailabilityChecker
{
    public static bool Covers(
        IReadOnlyCollection<NurseAvailability> slots,
        DateTime startAt,
        DateTime endAt)
    {
        var day = (int)startAt.DayOfWeek;
        var startTime = TimeOnly.FromDateTime(startAt);

        var slot = slots.FirstOrDefault(s =>
            s.DayOfWeek == day
            && s.StartTime <= startTime
            && s.EndTime >= startTime);

        if (slot is null)
        {
            return false;
        }

        if (endAt.Date != startAt.Date)
        {
            return true;
        }

        var endTime = TimeOnly.FromDateTime(endAt);

        return slot.EndTime >= endTime;
    }
}
